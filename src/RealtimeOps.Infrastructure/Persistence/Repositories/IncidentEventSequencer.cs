using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Infrastructure.Persistence.Repositories;

public class IncidentEventSequencer : IIncidentEventSequencer
{
    private readonly AppDbContext _db;

    public IncidentEventSequencer(AppDbContext db) => _db = db;

    public async Task<long> AllocateNextAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var tracked = _db.Incidents.Local.FirstOrDefault(i => i.Id == incidentId);
        var ambientTransaction = _db.Database.CurrentTransaction;
        await using var localTransaction = ambientTransaction is null ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        var current = (await _db.Database.SqlQueryRaw<Row>(
                "SELECT last_event_sequence, xmin::text::bigint AS version FROM incidents WHERE id = {0} FOR UPDATE", incidentId)
            .ToListAsync(cancellationToken)).SingleOrDefault()
            ?? throw new InvalidOperationException($"Incident {incidentId} was not found while allocating an event sequence.");

        if (tracked is not null && _db.Entry(tracked).State == EntityState.Modified && tracked.Version != current.Version)
            throw new DbUpdateConcurrencyException($"Incident {incidentId} was modified by someone else.");

        var updated = (await _db.Database.SqlQueryRaw<Row>(
                "UPDATE incidents SET last_event_sequence = last_event_sequence + 1 WHERE id = {0} RETURNING last_event_sequence, xmin::text::bigint AS version", incidentId)
            .ToListAsync(cancellationToken)).Single();

        if (localTransaction is not null) await localTransaction.CommitAsync(cancellationToken);

        // The statement above changed the row, so a later save of the loaded incident needs the new version.
        if (tracked is not null)
        {
            SetSaved(_db.Entry(tracked).Property(i => i.Version), (uint)updated.Version);
            SetSaved(_db.Entry(tracked).Property(i => i.LastEventSequence), updated.LastEventSequence);
        }

        return updated.LastEventSequence;
    }

    private static void SetSaved<T>(PropertyEntry<Incident, T> property, T value)
    {
        property.CurrentValue = value;
        property.OriginalValue = value;
        property.IsModified = false;
    }

    private sealed record Row(long LastEventSequence, long Version);
}
