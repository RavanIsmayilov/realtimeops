using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Workspaces;

public class WorkspaceService : IWorkspaceService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IOutboxWriter _outbox;
    private readonly IAuditWriter _audit;

    public WorkspaceService(IApplicationDbContext db, IWorkspaceAccessService access, IOutboxWriter outbox, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _outbox = outbox;
        _audit = audit;
    }

    public async Task<Result<WorkspaceDto>> CreateAsync(Guid ownerUserId, CreateWorkspaceRequest request, CancellationToken cancellationToken)
    {
        var slugTaken = await _db.Workspaces.AnyAsync(w => w.Slug == request.Slug, cancellationToken);
        if (slugTaken) return Result.Failure<WorkspaceDto>(Error.Conflict("A workspace with this slug already exists."));

        var workspace = new Workspace(request.Name, request.Slug, ownerUserId);
        _db.Workspaces.Add(workspace);
        _db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, ownerUserId, WorkspaceRole.Owner));
        _audit.Record(workspace.Id, "WorkspaceCreated", nameof(Workspace), workspace.Id);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(workspace));
    }

    public async Task<Result<IReadOnlyList<WorkspaceDto>>> GetForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var workspaces = await _db.WorkspaceMembers.AsNoTracking()
            .Where(m => m.UserId == userId && m.IsActive)
            .Join(_db.Workspaces.AsNoTracking(), m => m.WorkspaceId, w => w.Id, (m, w) => w)
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<WorkspaceDto>>(workspaces.Select(ToDto).ToList());
    }

    public async Task<Result<WorkspaceDto>> GetByIdAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var workspace = await _db.Workspaces.AsNoTracking().FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
        return workspace is null
            ? Result.Failure<WorkspaceDto>(Error.NotFound("Workspace not found."))
            : Result.Success(ToDto(workspace));
    }

    public async Task<Result<IReadOnlyList<WorkspaceMemberDto>>> GetMembersAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);

        var members = await (
            from m in _db.WorkspaceMembers.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.WorkspaceId == workspaceId
            orderby u.DisplayName
            select new WorkspaceMemberDto(m.Id, m.UserId, u.DisplayName, u.Email, m.Role, m.IsActive, m.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<WorkspaceMemberDto>>(members);
    }

    public async Task<Result<WorkspaceInvitationDto>> InviteMemberAsync(Guid workspaceId, Guid actorUserId, InviteMemberRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageMembers, cancellationToken);

        var token = Convert.ToHexString(Guid.NewGuid().ToByteArray()) + Convert.ToHexString(Guid.NewGuid().ToByteArray());
        var invitation = new WorkspaceInvitation(workspaceId, request.Email, request.Role, actorUserId, token, TimeSpan.FromDays(7));
        _db.WorkspaceInvitations.Add(invitation);
        _audit.Record(workspaceId, "MemberInvited", nameof(WorkspaceInvitation), invitation.Id, new { request.Email, request.Role });

        _outbox.Enqueue(workspaceId, OutboxMessageTypes.EmailDelivery, new
        {
            Kind = "WorkspaceInvitation",
            request.Email,
            invitation.Token,
            WorkspaceId = workspaceId
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(new WorkspaceInvitationDto(invitation.Id, invitation.Email, invitation.Role, invitation.Status.ToString(), invitation.ExpiresAtUtc));
    }

    public async Task<Result> AcceptInvitationAsync(string token, Guid userId, CancellationToken cancellationToken)
    {
        var invitation = await _db.WorkspaceInvitations.FirstOrDefaultAsync(i => i.Token == token, cancellationToken);
        if (invitation is null) return Result.Failure(Error.NotFound("Invitation not found."));
        if (invitation.IsExpired)
        {
            invitation.MarkExpired();
            await _db.SaveChangesAsync(cancellationToken);
            return Result.Failure(Error.Conflict("Invitation has expired."));
        }

        invitation.Accept();

        var existingMember = await _db.WorkspaceMembers
            .FirstOrDefaultAsync(m => m.WorkspaceId == invitation.WorkspaceId && m.UserId == userId, cancellationToken);
        if (existingMember is null)
            _db.WorkspaceMembers.Add(new WorkspaceMember(invitation.WorkspaceId, userId, invitation.Role));
        else
            existingMember.Reactivate();

        _audit.Record(invitation.WorkspaceId, "InvitationAccepted", nameof(WorkspaceMember), userId);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ChangeMemberRoleAsync(Guid workspaceId, Guid actorUserId, Guid memberUserId, WorkspaceRole role, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageMembers, cancellationToken);

        var member = await _db.WorkspaceMembers.FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == memberUserId, cancellationToken);
        if (member is null) return Result.Failure(Error.NotFound("Member not found."));

        if (member.Role == WorkspaceRole.Owner && role != WorkspaceRole.Owner)
        {
            var ownerCount = await _db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId && m.Role == WorkspaceRole.Owner && m.IsActive, cancellationToken);
            if (ownerCount <= 1) return Result.Failure(Error.Conflict("A workspace must retain at least one owner."));
        }

        member.ChangeRole(role);
        _audit.Record(workspaceId, "MemberRoleChanged", nameof(WorkspaceMember), member.Id, new { NewRole = role.ToString() });
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> RemoveMemberAsync(Guid workspaceId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageMembers, cancellationToken);

        var member = await _db.WorkspaceMembers.FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == memberUserId, cancellationToken);
        if (member is null) return Result.Failure(Error.NotFound("Member not found."));

        if (member.Role == WorkspaceRole.Owner)
        {
            var ownerCount = await _db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId && m.Role == WorkspaceRole.Owner && m.IsActive, cancellationToken);
            if (ownerCount <= 1) return Result.Failure(Error.Conflict("A workspace must retain at least one owner."));
        }

        member.Deactivate();
        _audit.Record(workspaceId, "MemberRemoved", nameof(WorkspaceMember), member.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static WorkspaceDto ToDto(Workspace w) => new(w.Id, w.Name, w.Slug, w.OwnerUserId, w.CreatedAtUtc);
}
