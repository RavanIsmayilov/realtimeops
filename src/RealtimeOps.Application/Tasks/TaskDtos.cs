using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Tasks;

public sealed record IncidentTaskDto(Guid Id, Guid IncidentId, string Title, string? Description, IncidentTaskStatus Status,
    IncidentTaskPriority Priority, Guid? AssigneeUserId, DateTimeOffset? DueAtUtc, Guid CreatedByUserId, Guid? CompletedByUserId,
    string? BlockedReason, string? CancellationReason, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? CompletedAtUtc, uint Version);

public sealed record CreateIncidentTaskRequest(string Title, string? Description, IncidentTaskPriority Priority, Guid? AssigneeUserId, DateTimeOffset? DueAtUtc);

public sealed record UpdateIncidentTaskRequest(string Title, string? Description, IncidentTaskPriority Priority, DateTimeOffset? DueAtUtc, uint Version);

public sealed record ChangeTaskStatusRequest(IncidentTaskStatus Status, string? Reason, uint Version);

public sealed record TaskFilterRequest(IncidentTaskStatus? Status, IncidentTaskPriority? Priority, Guid? AssigneeUserId);
