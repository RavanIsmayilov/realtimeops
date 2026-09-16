using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Timeline;

public sealed record TimelineEventDto(Guid Id, long Sequence, Guid? ActorUserId, TimelineEventType EventType,
    string Summary, string MetadataJson, DateTimeOffset OccurredAtUtc);
