using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Escalations;

public class EscalationScheduler : IEscalationScheduler
{
    private readonly IApplicationDbContext _db;

    public EscalationScheduler(IApplicationDbContext db) => _db = db;

    public async Task ScheduleForIncidentAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return;

        var policy = await _db.EscalationPolicies
            .Include(p => p.Levels)
            .Where(p => p.WorkspaceId == incident.WorkspaceId && p.IsActive &&
                        (p.AppliesToSeverity == null || p.AppliesToSeverity == incident.Severity))
            .OrderByDescending(p => p.AppliesToSeverity != null)
            .FirstOrDefaultAsync(cancellationToken);

        if (policy is null) return;

        var cursor = incident.StartedAtUtc;
        foreach (var level in policy.Levels.OrderBy(l => l.Order))
        {
            cursor = cursor.Add(level.Delay);
            var alreadyExists = await _db.EscalationOccurrences.AnyAsync(o =>
                o.IncidentId == incidentId && o.EscalationLevelId == level.Id && o.RepeatIndex == 0, cancellationToken);
            if (alreadyExists) continue;

            _db.EscalationOccurrences.Add(new EscalationOccurrence(
                incidentId, incident.WorkspaceId, policy.Id, level.Id, level.Order, 0, cursor));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelForIncidentAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var pending = await _db.EscalationOccurrences
            .Where(o => o.IncidentId == incidentId && o.Status == EscalationOccurrenceStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var occurrence in pending) occurrence.Cancel();
        await _db.SaveChangesAsync(cancellationToken);
    }
}
