using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class IncidentResponder : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid UserId { get; private set; }
    public ResponderRole Role { get; private set; }
    public DateTimeOffset JoinedAtUtc { get; private set; }
    public DateTimeOffset? LeftAtUtc { get; private set; }

    private IncidentResponder() { }

    public IncidentResponder(Guid incidentId, Guid userId, ResponderRole role)
    {
        IncidentId = incidentId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = DateTimeOffset.UtcNow;
    }

    public void ChangeRole(ResponderRole role) => Role = role;

    public void MarkLeft() => LeftAtUtc = DateTimeOffset.UtcNow;
}
