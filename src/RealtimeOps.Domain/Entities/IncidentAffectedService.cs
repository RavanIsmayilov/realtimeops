using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class IncidentAffectedService : Entity
{
    public Guid IncidentId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private IncidentAffectedService() { }

    public IncidentAffectedService(Guid incidentId, Guid serviceId)
    {
        IncidentId = incidentId;
        ServiceId = serviceId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}
