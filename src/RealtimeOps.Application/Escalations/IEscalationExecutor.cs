namespace RealtimeOps.Application.Escalations;

public interface IEscalationExecutor
{
    Task ExecuteAsync(Guid escalationOccurrenceId, CancellationToken cancellationToken);
}
