using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Common.Security;

public sealed record WorkspaceAccessContext(Guid WorkspaceId, Guid UserId, WorkspaceRole Role);

public interface IWorkspaceAccessService
{
    Task<WorkspaceAccessContext?> GetMembershipAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<WorkspaceAccessContext> RequireMembershipAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task RequirePermissionAsync(Guid workspaceId, Guid userId, Permission permission, CancellationToken cancellationToken);
    Task<bool> HasIncidentAccessAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task RequireIncidentAccessAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task<Guid> RequireIncidentWorkspaceIdAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
}
