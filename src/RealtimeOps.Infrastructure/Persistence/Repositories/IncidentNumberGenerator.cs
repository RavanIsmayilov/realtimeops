using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Persistence.Repositories;

public class IncidentNumberGenerator : IIncidentNumberGenerator
{
    private readonly AppDbContext _db;

    public IncidentNumberGenerator(AppDbContext db) => _db = db;

    public async Task<string> NextAsync(Guid workspaceId, int year, CancellationToken cancellationToken)
    {
        // One statement, so that the first two incidents of a year cannot both get number 1.
        var numbers = await _db.Database.SqlQueryRaw<long>(
                """
                INSERT INTO incident_number_counters (id, workspace_id, year, last_value) VALUES ({0}, {1}, {2}, 1)
                ON CONFLICT (workspace_id, year) DO UPDATE SET last_value = incident_number_counters.last_value + 1
                RETURNING last_value
                """, Guid.NewGuid(), workspaceId, year)
            .ToListAsync(cancellationToken);
        return $"INC-{year}-{numbers.Single():000000}";
    }
}
