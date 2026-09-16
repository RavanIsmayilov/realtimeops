using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Escalations;

public sealed record EscalationLevelDto(Guid Id, int Order, TimeSpan Delay, Guid? TargetTeamId,
    IReadOnlyList<WorkspaceRole> TargetRoles, IReadOnlyList<Guid> NotificationChannelIds, EscalationRepeatPolicy RepeatPolicy);

public sealed record EscalationPolicyDto(Guid Id, string Name, string? Description, IncidentSeverity? AppliesToSeverity,
    bool IsActive, IReadOnlyList<EscalationLevelDto> Levels);

public sealed record CreateEscalationLevelRequest(int Order, int DelayMinutes, Guid? TargetTeamId,
    IReadOnlyList<WorkspaceRole> TargetRoles, IReadOnlyList<Guid> NotificationChannelIds, EscalationRepeatPolicy RepeatPolicy);

public sealed record CreateEscalationPolicyRequest(string Name, string? Description, IncidentSeverity? AppliesToSeverity,
    IReadOnlyList<CreateEscalationLevelRequest> Levels);

public sealed record UpdateEscalationPolicyRequest(string Name, string? Description, IncidentSeverity? AppliesToSeverity,
    bool IsActive, IReadOnlyList<CreateEscalationLevelRequest> Levels);

public sealed record EscalationHistoryEntryDto(Guid Id, int LevelOrder, int RepeatIndex, DateTimeOffset DueAtUtc,
    string Status, DateTimeOffset? TriggeredAtUtc);
