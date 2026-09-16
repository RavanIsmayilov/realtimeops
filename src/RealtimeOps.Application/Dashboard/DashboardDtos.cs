using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Dashboard;

public sealed record DashboardRangeRequest(string Preset, DateTimeOffset? FromUtc, DateTimeOffset? ToUtc);

public sealed record SeverityCountDto(IncidentSeverity Severity, int Count);
public sealed record StatusCountDto(IncidentStatus Status, int Count);
public sealed record ServiceIncidentCountDto(Guid ServiceId, string ServiceName, int Count);

public sealed record OverdueTaskDto(Guid TaskId, Guid IncidentId, string Title, DateTimeOffset DueAtUtc, Guid? AssigneeUserId);

public sealed record ActiveResponderDto(Guid UserId, string DisplayName, Guid IncidentId, string IncidentNumber);

public sealed record PeriodIncidentCountDto(DateOnly PeriodStart, int Count);

public sealed record DashboardSummaryDto(
    int ActiveIncidentCount,
    IReadOnlyList<SeverityCountDto> IncidentsBySeverity,
    IReadOnlyList<StatusCountDto> IncidentsByStatus,
    IReadOnlyList<ServiceIncidentCountDto> IncidentsByService,
    IReadOnlyList<Application.Timeline.TimelineEventDto> RecentTimelineActivity,
    int OpenTaskCount,
    IReadOnlyList<OverdueTaskDto> OverdueTasks,
    IReadOnlyList<ActiveResponderDto> CurrentResponders,
    double? AverageAcknowledgementMinutes,
    double? AverageResolutionMinutes,
    IReadOnlyList<PeriodIncidentCountDto> IncidentCountByPeriod,
    int EscalationCount,
    IReadOnlyList<ServiceIncidentCountDto> ServiceIncidentFrequency);
