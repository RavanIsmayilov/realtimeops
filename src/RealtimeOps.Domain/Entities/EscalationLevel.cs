using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class EscalationLevel : Entity
{
    private readonly List<Guid> _notificationChannelIds = new();
    private readonly List<WorkspaceRole> _roles = new();

    public Guid EscalationPolicyId { get; private set; }
    public int Order { get; private set; }
    public TimeSpan Delay { get; private set; }
    public Guid? TargetTeamId { get; private set; }
    public EscalationRepeatPolicy RepeatPolicy { get; private set; }

    public IReadOnlyCollection<WorkspaceRole> TargetRoles => _roles.AsReadOnly();
    public IReadOnlyCollection<Guid> NotificationChannelIds => _notificationChannelIds.AsReadOnly();

    private EscalationLevel() { }

    public EscalationLevel(Guid escalationPolicyId, int order, TimeSpan delay, Guid? targetTeamId,
        IReadOnlyCollection<WorkspaceRole> targetRoles, IReadOnlyCollection<Guid> notificationChannelIds,
        EscalationRepeatPolicy repeatPolicy)
    {
        EscalationPolicyId = escalationPolicyId;
        Order = order;
        Delay = delay;
        TargetTeamId = targetTeamId;
        RepeatPolicy = repeatPolicy;
        _roles.AddRange(targetRoles);
        _notificationChannelIds.AddRange(notificationChannelIds);
    }
}
