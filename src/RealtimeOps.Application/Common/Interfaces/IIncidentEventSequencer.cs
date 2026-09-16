namespace RealtimeOps.Application.Common.Interfaces;

public interface IIncidentEventSequencer
{
    Task<long> AllocateNextAsync(Guid incidentId, CancellationToken cancellationToken);
}
