using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Dashboard;

public interface IDashboardService
{
    Task<Result<DashboardSummaryDto>> GetSummaryAsync(Guid workspaceId, Guid userId, DashboardRangeRequest range, CancellationToken cancellationToken);
}
