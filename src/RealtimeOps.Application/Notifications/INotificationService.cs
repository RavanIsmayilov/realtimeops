using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Notifications;

public interface INotificationChannelService
{
    Task<Result<IReadOnlyList<NotificationChannelDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<NotificationChannelDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateNotificationChannelRequest request, CancellationToken cancellationToken);
    Task<Result<NotificationChannelDto>> UpdateAsync(Guid workspaceId, Guid channelId, Guid actorUserId, UpdateNotificationChannelRequest request, CancellationToken cancellationToken);
}

public interface INotificationQueryService
{
    Task<Result<IReadOnlyList<NotificationDeliveryDto>>> GetForUserAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<NotificationDeliveryDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
}
