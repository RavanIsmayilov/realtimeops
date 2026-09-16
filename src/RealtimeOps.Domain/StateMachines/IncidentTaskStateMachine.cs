using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.StateMachines;

public static class IncidentTaskStateMachine
{
    private static readonly Dictionary<IncidentTaskStatus, IncidentTaskStatus[]> Transitions = new()
    {
        [IncidentTaskStatus.Open] = new[] { IncidentTaskStatus.InProgress, IncidentTaskStatus.Blocked, IncidentTaskStatus.Cancelled, IncidentTaskStatus.Completed },
        [IncidentTaskStatus.InProgress] = new[] { IncidentTaskStatus.Blocked, IncidentTaskStatus.Completed, IncidentTaskStatus.Cancelled, IncidentTaskStatus.Open },
        [IncidentTaskStatus.Blocked] = new[] { IncidentTaskStatus.InProgress, IncidentTaskStatus.Open, IncidentTaskStatus.Cancelled },
        [IncidentTaskStatus.Completed] = new[] { IncidentTaskStatus.Open },
        [IncidentTaskStatus.Cancelled] = Array.Empty<IncidentTaskStatus>()
    };

    public static bool CanTransition(IncidentTaskStatus from, IncidentTaskStatus to)
    {
        if (from == to) return false;
        return Transitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }

    public static bool RequiresReason(IncidentTaskStatus to) =>
        to is IncidentTaskStatus.Blocked or IncidentTaskStatus.Cancelled;
}
