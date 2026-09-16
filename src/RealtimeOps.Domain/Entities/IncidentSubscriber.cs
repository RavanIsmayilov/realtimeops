using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class IncidentSubscriber : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private IncidentSubscriber() { }

    public IncidentSubscriber(Guid incidentId, Guid userId)
    {
        IncidentId = incidentId;
        UserId = userId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}
