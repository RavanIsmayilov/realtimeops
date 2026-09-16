using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class NotificationDelivery : Entity
{
    public Guid WorkspaceId { get; private set; }
    public Guid? IncidentId { get; private set; }
    public Guid? RecipientUserId { get; private set; }
    public Guid? NotificationChannelId { get; private set; }
    public NotificationEventType EventType { get; private set; }
    public string PayloadJson { get; private set; } = "{}";
    public string IdempotencyKey { get; private set; } = string.Empty;
    public NotificationDeliveryStatus Status { get; private set; } = NotificationDeliveryStatus.Pending;
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }

    private NotificationDelivery() { }

    public NotificationDelivery(Guid workspaceId, Guid? incidentId, Guid? recipientUserId, Guid? notificationChannelId,
        NotificationEventType eventType, string payloadJson, string idempotencyKey)
    {
        WorkspaceId = workspaceId;
        IncidentId = incidentId;
        RecipientUserId = recipientUserId;
        NotificationChannelId = notificationChannelId;
        EventType = eventType;
        PayloadJson = payloadJson;
        IdempotencyKey = idempotencyKey;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkSending() => Status = NotificationDeliveryStatus.Sending;

    public void MarkDelivered()
    {
        Status = NotificationDeliveryStatus.Delivered;
        DeliveredAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string error, DateTimeOffset? nextAttemptAtUtc, int maxAttempts)
    {
        AttemptCount++;
        LastError = error;
        Status = AttemptCount >= maxAttempts ? NotificationDeliveryStatus.DeadLettered : NotificationDeliveryStatus.Failed;
        NextAttemptAtUtc = Status == NotificationDeliveryStatus.Failed ? nextAttemptAtUtc : null;
    }
}
