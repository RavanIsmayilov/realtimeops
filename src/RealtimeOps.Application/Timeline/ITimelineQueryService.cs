using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Timeline;

public interface ITimelineQueryService
{
    Task<Result<CursorPageResult<TimelineEventDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CursorPageRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<TimelineEventDto>>> GetSinceSequenceAsync(Guid incidentId, Guid userId, long sinceSequence, CancellationToken cancellationToken);
}
