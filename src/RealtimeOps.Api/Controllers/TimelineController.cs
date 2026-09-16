using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Timeline;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/incidents/{incidentId:guid}/timeline")]
public class TimelineController : ApiControllerBase
{
    private readonly ITimelineQueryService _timelineQueryService;

    public TimelineController(ITimelineQueryService timelineQueryService) => _timelineQueryService = timelineQueryService;

    [HttpGet]
    public async Task<ActionResult<CursorPageResult<TimelineEventDto>>> GetForIncident(Guid incidentId,
        [FromQuery] string? cursor, [FromQuery] int limit = 50, CancellationToken cancellationToken = default) =>
        FromResult(await _timelineQueryService.GetForIncidentAsync(incidentId, CurrentUserId, new CursorPageRequest(cursor, limit), cancellationToken));

    [HttpGet("since/{sinceSequence:long}")]
    public async Task<ActionResult<IReadOnlyList<TimelineEventDto>>> GetSince(Guid incidentId, long sinceSequence, CancellationToken cancellationToken) =>
        FromResult(await _timelineQueryService.GetSinceSequenceAsync(incidentId, CurrentUserId, sinceSequence, cancellationToken));
}
