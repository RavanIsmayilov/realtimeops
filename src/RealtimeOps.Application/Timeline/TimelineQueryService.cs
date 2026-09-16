using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;

namespace RealtimeOps.Application.Timeline;

public class TimelineQueryService : ITimelineQueryService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;

    public TimelineQueryService(IApplicationDbContext db, IWorkspaceAccessService access)
    {
        _db = db;
        _access = access;
    }

    public async Task<Result<CursorPageResult<TimelineEventDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CursorPageRequest request, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);

        long afterSequence = 0;
        if (!string.IsNullOrEmpty(request.Cursor) && long.TryParse(request.Cursor, out var parsed))
            afterSequence = parsed;

        var limit = Math.Clamp(request.Limit, 1, 200);

        var items = await _db.TimelineEvents.AsNoTracking()
            .Where(t => t.IncidentId == incidentId && t.Sequence > afterSequence)
            .OrderBy(t => t.Sequence)
            .Take(limit + 1)
            .Select(t => new TimelineEventDto(t.Id, t.Sequence, t.ActorUserId, t.EventType, t.Summary, t.MetadataJson, t.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        var hasMore = items.Count > limit;
        if (hasMore) items.RemoveAt(items.Count - 1);
        var nextCursor = items.Count > 0 ? items[^1].Sequence.ToString() : request.Cursor;

        return Result.Success(new CursorPageResult<TimelineEventDto>(items, hasMore ? nextCursor : null, hasMore));
    }

    public async Task<Result<IReadOnlyList<TimelineEventDto>>> GetSinceSequenceAsync(Guid incidentId, Guid userId, long sinceSequence, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);

        var items = await _db.TimelineEvents.AsNoTracking()
            .Where(t => t.IncidentId == incidentId && t.Sequence > sinceSequence)
            .OrderBy(t => t.Sequence)
            .Select(t => new TimelineEventDto(t.Id, t.Sequence, t.ActorUserId, t.EventType, t.Summary, t.MetadataJson, t.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<TimelineEventDto>>(items);
    }
}
