using System.Text.Json;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Timeline;

public class TimelineWriter : ITimelineWriter
{
    private readonly IApplicationDbContext _db;
    private readonly IIncidentEventSequencer _sequencer;
    private readonly IOutboxWriter _outbox;

    public TimelineWriter(IApplicationDbContext db, IIncidentEventSequencer sequencer, IOutboxWriter outbox)
    {
        _db = db;
        _sequencer = sequencer;
        _outbox = outbox;
    }

    public async Task<TimelineEventDto> WriteAsync(Guid incidentId, Guid workspaceId, TimelineEventType eventType,
        string summary, object? metadata, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var sequence = await _sequencer.AllocateNextAsync(incidentId, cancellationToken);
        var metadataJson = metadata is null ? "{}" : JsonSerializer.Serialize(metadata);

        var entry = new TimelineEvent(incidentId, workspaceId, sequence, eventType, summary, metadataJson, actorUserId);
        _db.TimelineEvents.Add(entry);

        var dto = new TimelineEventDto(entry.Id, entry.Sequence, entry.ActorUserId, entry.EventType, entry.Summary, entry.MetadataJson, entry.OccurredAtUtc);
        _outbox.Enqueue(workspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incidentId}",
            EventName = RealtimeEventNames.TimelineEventCreated,
            Payload = dto
        });

        return dto;
    }
}
