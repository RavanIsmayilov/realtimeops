using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Audit;

public interface IAuditQueryService
{
    Task<Result<PagedResult<AuditLogDto>>> GetForWorkspaceAsync(Guid workspaceId, Guid userId, AuditLogFilterRequest filter, CancellationToken cancellationToken);
}
