using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.Exceptions;
using RealtimeOps.Domain.StateMachines;

namespace RealtimeOps.Domain.Entities;

public class IncidentRunbookStep : Entity
{
    public Guid IncidentRunbookId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Instructions { get; private set; } = string.Empty;
    public bool IsRequired { get; private set; }
    public string? DefaultOwnerRole { get; private set; }
    public int SortOrder { get; private set; }
    public RunbookStepState State { get; private set; } = RunbookStepState.Pending;
    public Guid? AssigneeUserId { get; private set; }
    public string? SkipReason { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    private IncidentRunbookStep() { }

    public IncidentRunbookStep(Guid incidentRunbookId, string title, string instructions, bool isRequired,
        string? defaultOwnerRole, int sortOrder)
    {
        IncidentRunbookId = incidentRunbookId;
        Title = title;
        Instructions = instructions;
        IsRequired = isRequired;
        DefaultOwnerRole = defaultOwnerRole;
        SortOrder = sortOrder;
    }

    public void Assign(Guid? userId) => AssigneeUserId = userId;

    public void ChangeState(RunbookStepState newState, string? reason = null)
    {
        if (!RunbookStepStateMachine.CanTransition(State, newState))
            throw new InvalidRunbookStepTransitionException(State.ToString(), newState.ToString());

        if (RunbookStepStateMachine.RequiresReason(newState) && string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A reason is required to skip a runbook step.");

        State = newState;
        switch (newState)
        {
            case RunbookStepState.InProgress:
                StartedAtUtc = DateTimeOffset.UtcNow;
                break;
            case RunbookStepState.Completed:
                CompletedAtUtc = DateTimeOffset.UtcNow;
                break;
            case RunbookStepState.Skipped:
                SkipReason = reason;
                CompletedAtUtc = DateTimeOffset.UtcNow;
                break;
            case RunbookStepState.Pending:
                StartedAtUtc = null;
                CompletedAtUtc = null;
                SkipReason = null;
                break;
        }
    }
}
