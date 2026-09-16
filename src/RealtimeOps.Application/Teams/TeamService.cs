using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Teams;

public class TeamService : ITeamService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IAuditWriter _audit;

    public TeamService(IApplicationDbContext db, IWorkspaceAccessService access, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _audit = audit;
    }

    public async Task<Result<IReadOnlyList<TeamDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var teams = await _db.Teams.AsNoTracking().Where(t => t.WorkspaceId == workspaceId).ToListAsync(cancellationToken);
        var dtos = new List<TeamDto>();
        foreach (var team in teams) dtos.Add(await ToDtoAsync(team, cancellationToken));
        return Result.Success<IReadOnlyList<TeamDto>>(dtos);
    }

    public async Task<Result<TeamDto>> GetByIdAsync(Guid workspaceId, Guid teamId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var team = await _db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teamId && t.WorkspaceId == workspaceId, cancellationToken);
        return team is null ? Result.Failure<TeamDto>(Error.NotFound("Team not found.")) : Result.Success(await ToDtoAsync(team, cancellationToken));
    }

    public async Task<Result<TeamDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateTeamRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageTeams, cancellationToken);
        var team = new Team(workspaceId, request.Name, request.Description);
        if (request.TeamLeadUserId.HasValue) team.Update(request.Name, request.Description, request.TeamLeadUserId, true);
        _db.Teams.Add(team);
        _audit.Record(workspaceId, "TeamCreated", nameof(Team), team.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(await ToDtoAsync(team, cancellationToken));
    }

    public async Task<Result<TeamDto>> UpdateAsync(Guid workspaceId, Guid teamId, Guid actorUserId, UpdateTeamRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageTeams, cancellationToken);
        var team = await _db.Teams.FirstOrDefaultAsync(t => t.Id == teamId && t.WorkspaceId == workspaceId, cancellationToken);
        if (team is null) return Result.Failure<TeamDto>(Error.NotFound("Team not found."));

        team.Update(request.Name, request.Description, request.TeamLeadUserId, request.IsActive);
        _audit.Record(workspaceId, "TeamUpdated", nameof(Team), team.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(await ToDtoAsync(team, cancellationToken));
    }

    public async Task<Result> AddMemberAsync(Guid workspaceId, Guid teamId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageTeams, cancellationToken);
        var team = await _db.Teams.Include(t => t.Members).FirstOrDefaultAsync(t => t.Id == teamId && t.WorkspaceId == workspaceId, cancellationToken);
        if (team is null) return Result.Failure(Error.NotFound("Team not found."));

        team.AddMember(memberUserId);
        _audit.Record(workspaceId, "TeamMemberAdded", nameof(Team), team.Id, new { memberUserId });
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> RemoveMemberAsync(Guid workspaceId, Guid teamId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageTeams, cancellationToken);
        var team = await _db.Teams.Include(t => t.Members).FirstOrDefaultAsync(t => t.Id == teamId && t.WorkspaceId == workspaceId, cancellationToken);
        if (team is null) return Result.Failure(Error.NotFound("Team not found."));

        team.RemoveMember(memberUserId);
        _audit.Record(workspaceId, "TeamMemberRemoved", nameof(Team), team.Id, new { memberUserId });
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<TeamDto> ToDtoAsync(Team team, CancellationToken cancellationToken)
    {
        var memberIds = team.Members.Select(m => m.UserId).ToList();
        var members = await _db.Users.AsNoTracking()
            .Where(u => memberIds.Contains(u.Id))
            .Select(u => new TeamMemberDto(u.Id, u.DisplayName, u.Email))
            .ToListAsync(cancellationToken);

        return new TeamDto(team.Id, team.Name, team.Description, team.TeamLeadUserId, team.IsActive, members);
    }
}
