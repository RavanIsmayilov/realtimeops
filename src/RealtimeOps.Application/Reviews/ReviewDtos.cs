using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Reviews;

public sealed record CorrectiveActionDto(Guid Id, string Description, Guid? OwnerUserId, DateTimeOffset? DueAtUtc, Guid? ConvertedToTaskId);

public sealed record PostIncidentReviewDto(Guid Id, Guid IncidentId, string? ExecutiveSummary, string? CustomerImpact,
    string? DetectionAnalysis, string? ResponseAnalysis, string? RootCauseDescription, string? WhatWentWell, string? WhatWentPoorly,
    Guid? ReviewOwnerUserId, PostIncidentReviewStatus Status, DateTimeOffset? ReviewDueAtUtc,
    IReadOnlyList<CorrectiveActionDto> CorrectiveActions, uint Version);

public sealed record UpdateReviewContentRequest(string? ExecutiveSummary, string? CustomerImpact, string? DetectionAnalysis,
    string? ResponseAnalysis, string? RootCauseDescription, string? WhatWentWell, string? WhatWentPoorly);

public sealed record AssignReviewOwnerRequest(Guid? OwnerUserId, DateTimeOffset? DueAtUtc);

public sealed record ChangeReviewStatusRequest(PostIncidentReviewStatus Status);

public sealed record AddCorrectiveActionRequest(string Description, Guid? OwnerUserId, DateTimeOffset? DueAtUtc);
