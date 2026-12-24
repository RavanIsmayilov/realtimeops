using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.StateMachines;

public static class IncidentStateMachine
{
    private static readonly Dictionary<IncidentStatus, IncidentStatus[]> ForwardTransitions = new()
    {
        [IncidentStatus.Reported] = new[] { IncidentStatus.Investigating, IncidentStatus.Cancelled },
        [IncidentStatus.Investigating] = new[] { IncidentStatus.Identified, IncidentStatus.Cancelled },
        [IncidentStatus.Identified] = new[] { IncidentStatus.Monitoring, IncidentStatus.Resolved, IncidentStatus.Cancelled },
        [IncidentStatus.Monitoring] = new[] { IncidentStatus.Resolved, IncidentStatus.Cancelled },
        [IncidentStatus.Resolved] = new[] { IncidentStatus.Closed },
        [IncidentStatus.Closed] = Array.Empty<IncidentStatus>(),
        [IncidentStatus.Cancelled] = Array.Empty<IncidentStatus>()
    };

    private static readonly Dictionary<IncidentStatus, IncidentStatus[]> RollbackTransitions = new()
    {
        [IncidentStatus.Monitoring] = new[] { IncidentStatus.Investigating, IncidentStatus.Identified },
        [IncidentStatus.Resolved] = new[] { IncidentStatus.Investigating, IncidentStatus.Identified, IncidentStatus.Monitoring },
        [IncidentStatus.Identified] = new[] { IncidentStatus.Investigating }
    };

    // A list, because Entity Framework cannot translate Contains of a set.
    public static readonly IReadOnlyList<IncidentStatus> ActiveStatuses = new List<IncidentStatus>
    {
        IncidentStatus.Reported, IncidentStatus.Investigating, IncidentStatus.Identified, IncidentStatus.Monitoring
    };

    public static readonly IReadOnlySet<IncidentStatus> TerminalStatuses = new HashSet<IncidentStatus>
    {
        IncidentStatus.Closed, IncidentStatus.Cancelled
    };

    public static bool CanTransition(IncidentStatus from, IncidentStatus to)
    {
        if (from == to) return false;
        if (ForwardTransitions.TryGetValue(from, out var forward) && forward.Contains(to)) return true;
        if (RollbackTransitions.TryGetValue(from, out var rollback) && rollback.Contains(to)) return true;
        return false;
    }

    public static bool RequiresResolutionSummary(IncidentStatus to) => to == IncidentStatus.Resolved;
    public static bool RequiresFinalSummary(IncidentStatus to) => to == IncidentStatus.Closed;
    public static bool RequiresCancellationReason(IncidentStatus to) => to == IncidentStatus.Cancelled;
    public static bool IsReopen(IncidentStatus from, IncidentStatus to) =>
        (from == IncidentStatus.Resolved || from == IncidentStatus.Monitoring) &&
        RollbackTransitions.TryGetValue(from, out var targets) && targets.Contains(to);
}
