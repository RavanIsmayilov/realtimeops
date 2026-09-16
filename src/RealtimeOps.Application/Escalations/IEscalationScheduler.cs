namespace RealtimeOps.Application.Escalations;

public interface IEscalationScheduler
{
    Task ScheduleForIncidentAsync(Guid incidentId, CancellationToken cancellationToken);
    Task CancelForIncidentAsync(Guid incidentId, CancellationToken cancellationToken);
}
