using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Incidents;

public sealed record IncidentDto(
    Guid Id, string IncidentNumber, string Title, string Description, IncidentSeverity Severity, IncidentStatus Status,
    Guid? IncidentCommanderUserId, string? DetectionSource, string? CustomerImpactSummary, string? InternalSummary,
    string? ResolutionSummary, string? FinalSummary, string? CancellationReason,
    DateTimeOffset StartedAtUtc, DateTimeOffset? DetectedAtUtc, DateTimeOffset? AcknowledgedAtUtc,
    DateTimeOffset? ResolvedAtUtc, DateTimeOffset? ClosedAtUtc, Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, uint Version, long LastEventSequence,
    IReadOnlyList<Guid> AffectedServiceIds, IReadOnlyList<IncidentResponderDto> Responders);

public sealed record IncidentResponderDto(Guid Id, Guid UserId, string DisplayName, ResponderRole Role, DateTimeOffset JoinedAtUtc, DateTimeOffset? LeftAtUtc);

public sealed record IncidentSummaryDto(Guid Id, string IncidentNumber, string Title, IncidentSeverity Severity,
    IncidentStatus Status, Guid? IncidentCommanderUserId, DateTimeOffset StartedAtUtc, DateTimeOffset? ResolvedAtUtc);

public sealed record CreateIncidentRequest(string Title, string Description, IncidentSeverity Severity,
    string? DetectionSource, IReadOnlyList<Guid> AffectedServiceIds, DateTimeOffset? DetectedAtUtc);

public sealed record UpdateIncidentDetailsRequest(string Title, string Description, string? CustomerImpactSummary,
    string? InternalSummary, IReadOnlyList<Guid> AffectedServiceIds);

public sealed record ChangeIncidentStatusRequest(IncidentStatus Status, string? ResolutionSummary, string? FinalSummary,
    string? CancellationReason, uint Version);

public sealed record ChangeIncidentSeverityRequest(IncidentSeverity Severity, uint Version);

public sealed record AddResponderRequest(Guid UserId, ResponderRole Role);

public sealed record IncidentFilterRequest(IncidentStatus? Status, IncidentSeverity? Severity, Guid? ServiceId,
    Guid? AssignedToUserId, bool? ActiveOnly, int Page = 1, int PageSize = 25, string SortBy = "startedAt", bool SortDescending = true);
