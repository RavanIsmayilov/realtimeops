using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Persistence.Repositories;

public class IncidentEventSequencer : IIncidentEventSequencer
{
    private readonly AppDbContext _db;

    public IncidentEventSequencer(AppDbContext db) => _db = db;

    public async Task<long> AllocateNextAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var ambientTransaction = _db.Database.CurrentTransaction;
        var localTransaction = ambientTransaction is null ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            var current = await _db.Database.SqlQueryRaw<long>(
                    "SELECT last_event_sequence FROM incidents WHERE id = {0} FOR UPDATE", incidentId)
                .ToListAsync(cancellationToken);

            if (current.Count == 0)
                throw new InvalidOperationException($"Incident {incidentId} was not found while allocating an event sequence.");

            var nextValue = current[0] + 1;

            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE incidents SET last_event_sequence = {nextValue} WHERE id = {incidentId}", cancellationToken);

            if (localTransaction is not null) await localTransaction.CommitAsync(cancellationToken);
            return nextValue;
        }
        catch
        {
            if (localTransaction is not null) await localTransaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (localTransaction is not null) await localTransaction.DisposeAsync();
        }
    }
}
