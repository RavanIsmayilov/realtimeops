using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Events;

public sealed record IncidentCreatedDomainEvent(Guid IncidentId, Guid WorkspaceId, Guid CreatedByUserId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentStatusChangedDomainEvent(Guid IncidentId, Guid WorkspaceId, IncidentStatus From, IncidentStatus To, Guid ActorUserId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentSeverityChangedDomainEvent(Guid IncidentId, Guid WorkspaceId, IncidentSeverity From, IncidentSeverity To, Guid ActorUserId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record ResponderJoinedDomainEvent(Guid IncidentId, Guid WorkspaceId, Guid UserId, ResponderRole Role, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record ResponderLeftDomainEvent(Guid IncidentId, Guid WorkspaceId, Guid UserId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentCommanderAssignedDomainEvent(Guid IncidentId, Guid WorkspaceId, Guid UserId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentTaskCreatedDomainEvent(Guid TaskId, Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentTaskCompletedDomainEvent(Guid TaskId, Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record RunbookAttachedDomainEvent(Guid IncidentRunbookId, Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record RunbookStepCompletedDomainEvent(Guid IncidentRunbookStepId, Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record EscalationTriggeredDomainEvent(Guid EscalationOccurrenceId, Guid IncidentId, Guid WorkspaceId, int LevelOrder, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentResolvedDomainEvent(Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentClosedDomainEvent(Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record IncidentReopenedDomainEvent(Guid IncidentId, Guid WorkspaceId, DateTimeOffset OccurredAtUtc) : IDomainEvent;
