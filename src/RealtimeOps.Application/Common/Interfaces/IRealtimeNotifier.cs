namespace RealtimeOps.Application.Common.Interfaces;

public interface IRealtimeNotifier
{
    Task NotifyWorkspaceAsync(Guid workspaceId, string eventName, object payload, CancellationToken cancellationToken);
    Task NotifyIncidentAsync(Guid incidentId, string eventName, object payload, CancellationToken cancellationToken);
    Task NotifyUserAsync(Guid userId, string eventName, object payload, CancellationToken cancellationToken);
}

public static class RealtimeEventNames
{
    public const string IncidentCreated = "IncidentCreated";
    public const string IncidentUpdated = "IncidentUpdated";
    public const string IncidentStatusChanged = "IncidentStatusChanged";
    public const string IncidentSeverityChanged = "IncidentSeverityChanged";
    public const string ResponderJoined = "ResponderJoined";
    public const string ResponderLeft = "ResponderLeft";
    public const string ResponderAssignmentChanged = "ResponderAssignmentChanged";
    public const string TaskCreated = "TaskCreated";
    public const string TaskUpdated = "TaskUpdated";
    public const string TaskCompleted = "TaskCompleted";
    public const string MessageCreated = "MessageCreated";
    public const string MessageUpdated = "MessageUpdated";
    public const string TimelineEventCreated = "TimelineEventCreated";
    public const string RunbookProgressChanged = "RunbookProgressChanged";
    public const string EscalationTriggered = "EscalationTriggered";
    public const string NotificationDeliveryUpdated = "NotificationDeliveryUpdated";
    public const string PresenceChanged = "PresenceChanged";
    public const string TypingIndicator = "TypingIndicator";
}
