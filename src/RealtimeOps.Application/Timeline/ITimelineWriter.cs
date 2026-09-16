using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Timeline;

public interface ITimelineWriter
{
    Task<TimelineEventDto> WriteAsync(Guid incidentId, Guid workspaceId, TimelineEventType eventType, string summary,
        object? metadata, Guid? actorUserId, CancellationToken cancellationToken);
}
