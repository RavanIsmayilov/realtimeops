namespace RealtimeOps.Domain.Enums;

public enum WorkspaceRole
{
    Owner = 0,
    Administrator = 1,
    IncidentCommander = 2,
    Responder = 3,
    Observer = 4
}

public enum ServiceCriticality
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum IncidentStatus
{
    Reported = 0,
    Investigating = 1,
    Identified = 2,
    Monitoring = 3,
    Resolved = 4,
    Closed = 5,
    Cancelled = 6
}

public enum IncidentSeverity
{
    SEV1 = 0,
    SEV2 = 1,
    SEV3 = 2,
    SEV4 = 3
}

public enum ResponderRole
{
    IncidentCommander = 0,
    TechnicalLead = 1,
    CommunicationsLead = 2,
    Responder = 3,
    Observer = 4
}

public enum IncidentTaskStatus
{
    Open = 0,
    InProgress = 1,
    Blocked = 2,
    Completed = 3,
    Cancelled = 4
}

public enum IncidentTaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public enum TimelineEventType
{
    IncidentCreated = 0,
    StatusChanged = 1,
    SeverityChanged = 2,
    CommanderAssigned = 3,
    ResponderJoined = 4,
    ResponderLeft = 5,
    TaskCreated = 6,
    TaskCompleted = 7,
    RunbookAttached = 8,
    RunbookStepCompleted = 9,
    EscalationTriggered = 10,
    NotificationSent = 11,
    NoteAdded = 12,
    IncidentResolved = 13,
    IncidentClosed = 14,
    IncidentReopened = 15
}

public enum RunbookStepState
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Skipped = 3
}

public enum EscalationRepeatPolicy
{
    None = 0,
    RepeatUntilAcknowledged = 1
}

public enum EscalationOccurrenceStatus
{
    Pending = 0,
    Triggered = 1,
    Cancelled = 2
}

public enum NotificationChannelType
{
    InApp = 0,
    Webhook = 1,
    Email = 2
}

public enum NotificationEventType
{
    IncidentAssigned = 0,
    IncidentSeverityIncreased = 1,
    ResponderAdded = 2,
    TaskAssigned = 3,
    EscalationTriggered = 4,
    IncidentResolved = 5,
    IncidentReopened = 6
}

public enum NotificationDeliveryStatus
{
    Pending = 0,
    Sending = 1,
    Delivered = 2,
    Failed = 3,
    DeadLettered = 4
}

public enum OutboxMessageStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3,
    DeadLettered = 4
}

public enum PostIncidentReviewStatus
{
    NotStarted = 0,
    Draft = 1,
    InReview = 2,
    Completed = 3
}

public enum WorkspaceInvitationStatus
{
    Pending = 0,
    Accepted = 1,
    Revoked = 2,
    Expired = 3
}
