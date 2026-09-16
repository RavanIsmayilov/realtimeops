using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class EscalationOccurrence : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid EscalationPolicyId { get; private set; }
    public Guid EscalationLevelId { get; private set; }
    public int LevelOrder { get; private set; }
    public int RepeatIndex { get; private set; }
    public DateTimeOffset DueAtUtc { get; private set; }
    public EscalationOccurrenceStatus Status { get; private set; }
    public DateTimeOffset? TriggeredAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private EscalationOccurrence() { }

    public EscalationOccurrence(Guid incidentId, Guid workspaceId, Guid escalationPolicyId, Guid escalationLevelId,
        int levelOrder, int repeatIndex, DateTimeOffset dueAtUtc)
    {
        IncidentId = incidentId;
        WorkspaceId = workspaceId;
        EscalationPolicyId = escalationPolicyId;
        EscalationLevelId = escalationLevelId;
        LevelOrder = levelOrder;
        RepeatIndex = repeatIndex;
        DueAtUtc = dueAtUtc;
        Status = EscalationOccurrenceStatus.Pending;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkTriggered()
    {
        Status = EscalationOccurrenceStatus.Triggered;
        TriggeredAtUtc = DateTimeOffset.UtcNow;
    }

    public void Cancel() => Status = EscalationOccurrenceStatus.Cancelled;
}
