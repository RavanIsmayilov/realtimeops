using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Common.Security;

public sealed class WorkspaceAccessDeniedException : Exception
{
    public Error Error { get; }
    public WorkspaceAccessDeniedException(Error error) : base(error.Message) => Error = error;
}

public class WorkspaceAccessService : IWorkspaceAccessService
{
    private readonly IApplicationDbContext _db;

    public WorkspaceAccessService(IApplicationDbContext db) => _db = db;

    public async Task<WorkspaceAccessContext?> GetMembershipAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var member = await _db.WorkspaceMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.IsActive, cancellationToken);
        return member is null ? null : new WorkspaceAccessContext(workspaceId, userId, member.Role);
    }

    public async Task<WorkspaceAccessContext> RequireMembershipAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var context = await GetMembershipAsync(workspaceId, userId, cancellationToken);
        if (context is null)
            throw new WorkspaceAccessDeniedException(Error.Forbidden("You are not a member of this workspace."));
        return context;
    }

    public async Task RequirePermissionAsync(Guid workspaceId, Guid userId, Permission permission, CancellationToken cancellationToken)
    {
        var context = await RequireMembershipAsync(workspaceId, userId, cancellationToken);
        if (!RolePermissions.Has(context.Role, permission))
            throw new WorkspaceAccessDeniedException(Error.Forbidden($"Role '{context.Role}' does not have permission '{permission}'."));
    }

    public async Task<bool> HasIncidentAccessAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        var workspaceId = await _db.Incidents.AsNoTracking()
            .Where(i => i.Id == incidentId)
            .Select(i => (Guid?)i.WorkspaceId)
            .FirstOrDefaultAsync(cancellationToken);
        if (workspaceId is null) return false;
        var context = await GetMembershipAsync(workspaceId.Value, userId, cancellationToken);
        return context is not null;
    }

    public async Task RequireIncidentAccessAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await HasIncidentAccessAsync(incidentId, userId, cancellationToken))
            throw new WorkspaceAccessDeniedException(Error.Forbidden("You do not have access to this incident."));
    }

    public async Task<Guid> RequireIncidentWorkspaceIdAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        var workspaceId = await _db.Incidents.AsNoTracking()
            .Where(i => i.Id == incidentId)
            .Select(i => (Guid?)i.WorkspaceId)
            .FirstOrDefaultAsync(cancellationToken);

        if (workspaceId is null)
            throw new WorkspaceAccessDeniedException(Error.NotFound("Incident not found."));

        await RequireMembershipAsync(workspaceId.Value, userId, cancellationToken);
        return workspaceId.Value;
    }
}
