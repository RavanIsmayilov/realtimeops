using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Persistence.Repositories;

public class IncidentNumberGenerator : IIncidentNumberGenerator
{
    private readonly AppDbContext _db;

    public IncidentNumberGenerator(AppDbContext db) => _db = db;

    public async Task<string> NextAsync(Guid workspaceId, int year, CancellationToken cancellationToken)
    {
        var ambientTransaction = _db.Database.CurrentTransaction;
        var localTransaction = ambientTransaction is null ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            var existing = await _db.Database.SqlQueryRaw<long>(
                    "SELECT last_value FROM incident_number_counters WHERE workspace_id = {0} AND year = {1} FOR UPDATE",
                    workspaceId, year)
                .ToListAsync(cancellationToken);

            long nextValue;

            if (existing.Count > 0)
            {
                nextValue = existing[0] + 1;
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE incident_number_counters SET last_value = {nextValue} WHERE workspace_id = {workspaceId} AND year = {year}",
                    cancellationToken);
            }
            else
            {
                nextValue = 1;
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO incident_number_counters (id, workspace_id, year, last_value) VALUES ({Guid.NewGuid()}, {workspaceId}, {year}, {nextValue})",
                    cancellationToken);
            }

            if (localTransaction is not null) await localTransaction.CommitAsync(cancellationToken);
            return $"INC-{year}-{nextValue:000000}";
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
