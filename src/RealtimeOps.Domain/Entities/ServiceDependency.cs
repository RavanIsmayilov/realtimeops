using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class ServiceDependency : Entity
{
    public Guid ServiceId { get; private set; }
    public Guid DependsOnServiceId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private ServiceDependency() { }

    public ServiceDependency(Guid serviceId, Guid dependsOnServiceId)
    {
        ServiceId = serviceId;
        DependsOnServiceId = dependsOnServiceId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}
