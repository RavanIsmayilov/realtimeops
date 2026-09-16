using Microsoft.EntityFrameworkCore;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Escalations;

public class EscalationOccurrenceClaimer : IEscalationOccurrenceClaimer
{
    private readonly AppDbContext _db;

    public EscalationOccurrenceClaimer(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> ClaimDueAsync(int batchSize, CancellationToken cancellationToken)
    {
        var ids = await _db.Database.SqlQueryRaw<Guid>(
                """
                SELECT id FROM escalation_occurrences
                WHERE status = 0 AND due_at_utc <= now()
                ORDER BY due_at_utc
                LIMIT {0}
                FOR UPDATE SKIP LOCKED
                """, batchSize)
            .ToListAsync(cancellationToken);

        return ids;
    }
}
