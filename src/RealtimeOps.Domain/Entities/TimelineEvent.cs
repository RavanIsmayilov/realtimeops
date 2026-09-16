using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class TimelineEvent : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public long Sequence { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public TimelineEventType EventType { get; private set; }
    public string Summary { get; private set; } = string.Empty;
    public string MetadataJson { get; private set; } = "{}";
    public DateTimeOffset OccurredAtUtc { get; private set; }

    private TimelineEvent() { }

    public TimelineEvent(Guid incidentId, Guid workspaceId, long sequence, TimelineEventType eventType,
        string summary, string metadataJson, Guid? actorUserId)
    {
        IncidentId = incidentId;
        WorkspaceId = workspaceId;
        Sequence = sequence;
        EventType = eventType;
        Summary = summary;
        MetadataJson = metadataJson;
        ActorUserId = actorUserId;
        OccurredAtUtc = DateTimeOffset.UtcNow;
    }
}
