using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.Events;
using RealtimeOps.Domain.Exceptions;
using RealtimeOps.Domain.StateMachines;

namespace RealtimeOps.Domain.Entities;

public class IncidentTask : Entity, IAuditableEntity, IConcurrentEntity
{
    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public IncidentTaskStatus Status { get; private set; }
    public IncidentTaskPriority Priority { get; private set; }
    public Guid? AssigneeUserId { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Guid? CompletedByUserId { get; private set; }
    public string? BlockedReason { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public uint Version { get; private set; }

    private IncidentTask() { }

    public static IncidentTask Create(Guid incidentId, Guid workspaceId, string title, string? description,
        IncidentTaskPriority priority, Guid? assigneeUserId, DateTimeOffset? dueAtUtc, Guid createdByUserId)
    {
        var now = DateTimeOffset.UtcNow;
        var task = new IncidentTask
        {
            IncidentId = incidentId,
            WorkspaceId = workspaceId,
            Title = title,
            Description = description,
            Status = IncidentTaskStatus.Open,
            Priority = priority,
            AssigneeUserId = assigneeUserId,
            DueAtUtc = dueAtUtc,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        task.AddDomainEvent(new IncidentTaskCreatedDomainEvent(task.Id, incidentId, workspaceId, now));
        return task;
    }

    public void Update(string title, string? description, IncidentTaskPriority priority, DateTimeOffset? dueAtUtc)
    {
        Title = title;
        Description = description;
        Priority = priority;
        DueAtUtc = dueAtUtc;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Assign(Guid? assigneeUserId)
    {
        AssigneeUserId = assigneeUserId;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(IncidentTaskStatus newStatus, Guid actorUserId, string? reason = null)
    {
        if (!IncidentTaskStateMachine.CanTransition(Status, newStatus))
            throw new InvalidTaskTransitionException(Status.ToString(), newStatus.ToString());

        if (IncidentTaskStateMachine.RequiresReason(newStatus) && string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A reason is required for this task transition.");

        Status = newStatus;
        UpdatedAtUtc = DateTimeOffset.UtcNow;

        switch (newStatus)
        {
            case IncidentTaskStatus.Blocked:
                BlockedReason = reason;
                break;
            case IncidentTaskStatus.Cancelled:
                CancellationReason = reason;
                break;
            case IncidentTaskStatus.Completed:
                CompletedByUserId = actorUserId;
                CompletedAtUtc = UpdatedAtUtc;
                AddDomainEvent(new IncidentTaskCompletedDomainEvent(Id, IncidentId, WorkspaceId, UpdatedAtUtc));
                break;
            case IncidentTaskStatus.Open:
                BlockedReason = null;
                CompletedByUserId = null;
                CompletedAtUtc = null;
                break;
        }
    }
}
