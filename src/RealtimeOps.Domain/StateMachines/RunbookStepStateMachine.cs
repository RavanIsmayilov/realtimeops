using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.StateMachines;

public static class RunbookStepStateMachine
{
    private static readonly Dictionary<RunbookStepState, RunbookStepState[]> Transitions = new()
    {
        [RunbookStepState.Pending] = new[] { RunbookStepState.InProgress, RunbookStepState.Skipped },
        [RunbookStepState.InProgress] = new[] { RunbookStepState.Completed, RunbookStepState.Skipped, RunbookStepState.Pending },
        [RunbookStepState.Completed] = new[] { RunbookStepState.Pending },
        [RunbookStepState.Skipped] = new[] { RunbookStepState.Pending }
    };

    public static bool CanTransition(RunbookStepState from, RunbookStepState to)
    {
        if (from == to) return false;
        return Transitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }

    public static bool RequiresReason(RunbookStepState to) => to == RunbookStepState.Skipped;
}
