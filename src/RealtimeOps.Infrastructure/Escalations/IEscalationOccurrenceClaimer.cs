namespace RealtimeOps.Infrastructure.Escalations;

public interface IEscalationOccurrenceClaimer
{
    Task<IReadOnlyList<Guid>> ClaimDueAsync(int batchSize, CancellationToken cancellationToken);
}
