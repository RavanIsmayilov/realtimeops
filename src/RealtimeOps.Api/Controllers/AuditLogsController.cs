using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Audit;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/audit-logs")]
public class AuditLogsController : ApiControllerBase
{
    private readonly IAuditQueryService _auditQueryService;

    public AuditLogsController(IAuditQueryService auditQueryService) => _auditQueryService = auditQueryService;

    [HttpGet]
    public async Task<ActionResult<Application.Common.Models.PagedResult<AuditLogDto>>> GetAll(Guid workspaceId,
        [FromQuery] string? entityType, [FromQuery] Guid? actorUserId, [FromQuery] DateTimeOffset? fromUtc, [FromQuery] DateTimeOffset? toUtc,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        var filter = new AuditLogFilterRequest(entityType, actorUserId, fromUtc, toUtc, page, pageSize);
        return FromResult(await _auditQueryService.GetForWorkspaceAsync(workspaceId, CurrentUserId, filter, cancellationToken));
    }
}
