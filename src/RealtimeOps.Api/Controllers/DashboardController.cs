using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Dashboard;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/[controller]")]
public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) => _dashboardService = dashboardService;

    [HttpGet]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(Guid workspaceId,
        [FromQuery] string preset = "last7days", [FromQuery] DateTimeOffset? fromUtc = null, [FromQuery] DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetSummaryAsync(workspaceId, CurrentUserId, new DashboardRangeRequest(preset, fromUtc, toUtc), cancellationToken));
}
