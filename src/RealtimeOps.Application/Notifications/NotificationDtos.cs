using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Notifications;

public sealed record NotificationChannelDto(Guid Id, string Name, NotificationChannelType Type, string? WebhookUrl, string? MaskedSecret, bool IsActive);

public sealed record CreateNotificationChannelRequest(string Name, NotificationChannelType Type, string? WebhookUrl, string? Secret);

public sealed record UpdateNotificationChannelRequest(string Name, string? WebhookUrl, string? Secret, bool IsActive);

public sealed record NotificationDeliveryDto(Guid Id, Guid? IncidentId, Guid? RecipientUserId, Guid? NotificationChannelId,
    NotificationEventType EventType, NotificationDeliveryStatus Status, int AttemptCount, string? LastError,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? DeliveredAtUtc);
