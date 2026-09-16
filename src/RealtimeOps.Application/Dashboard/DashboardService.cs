using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.StateMachines;

namespace RealtimeOps.Application.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;

    public DashboardService(IApplicationDbContext db, IWorkspaceAccessService access)
    {
        _db = db;
        _access = access;
    }

    public async Task<Result<DashboardSummaryDto>> GetSummaryAsync(Guid workspaceId, Guid userId, DashboardRangeRequest range, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);

        var (fromUtc, toUtc) = ResolveRange(range);

        var activeIncidentCount = await _db.Incidents.AsNoTracking()
            .CountAsync(i => i.WorkspaceId == workspaceId && IncidentStateMachine.ActiveStatuses.Contains(i.Status), cancellationToken);

        var incidentsInRange = _db.Incidents.AsNoTracking()
            .Where(i => i.WorkspaceId == workspaceId && i.StartedAtUtc >= fromUtc && i.StartedAtUtc <= toUtc);

        var bySeverity = await incidentsInRange.GroupBy(i => i.Severity)
            .Select(g => new SeverityCountDto(g.Key, g.Count())).ToListAsync(cancellationToken);

        var byStatus = await incidentsInRange.GroupBy(i => i.Status)
            .Select(g => new StatusCountDto(g.Key, g.Count())).ToListAsync(cancellationToken);

        var byService = await (
            from i in incidentsInRange
            from a in i.AffectedServices
            join s in _db.Services.AsNoTracking() on a.ServiceId equals s.Id
            group s by new { s.Id, s.Name } into g
            select new ServiceIncidentCountDto(g.Key.Id, g.Key.Name, g.Count())
        ).ToListAsync(cancellationToken);

        var recentTimeline = await _db.TimelineEvents.AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId && t.OccurredAtUtc >= fromUtc && t.OccurredAtUtc <= toUtc)
            .OrderByDescending(t => t.OccurredAtUtc)
            .Take(25)
            .Select(t => new TimelineEventDto(t.Id, t.Sequence, t.ActorUserId, t.EventType, t.Summary, t.MetadataJson, t.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        var openTaskCount = await _db.IncidentTasks.AsNoTracking()
            .CountAsync(t => t.WorkspaceId == workspaceId && t.Status != IncidentTaskStatus.Completed && t.Status != IncidentTaskStatus.Cancelled, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var overdueTasks = await _db.IncidentTasks.AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId && t.DueAtUtc != null && t.DueAtUtc < now &&
                        t.Status != IncidentTaskStatus.Completed && t.Status != IncidentTaskStatus.Cancelled)
            .OrderBy(t => t.DueAtUtc)
            .Take(50)
            .Select(t => new OverdueTaskDto(t.Id, t.IncidentId, t.Title, t.DueAtUtc!.Value, t.AssigneeUserId))
            .ToListAsync(cancellationToken);

        var currentResponders = await (
            from r in _db.IncidentResponders.AsNoTracking()
            join i in _db.Incidents.AsNoTracking() on r.IncidentId equals i.Id
            join u in _db.Users.AsNoTracking() on r.UserId equals u.Id
            where i.WorkspaceId == workspaceId && r.LeftAtUtc == null && IncidentStateMachine.ActiveStatuses.Contains(i.Status)
            select new ActiveResponderDto(u.Id, u.DisplayName, i.Id, i.IncidentNumber)
        ).ToListAsync(cancellationToken);

        var ackTimes = await incidentsInRange.Where(i => i.AcknowledgedAtUtc != null)
            .Select(i => new { i.StartedAtUtc, i.AcknowledgedAtUtc })
            .ToListAsync(cancellationToken);
        var avgAck = ackTimes.Count > 0 ? ackTimes.Average(t => (t.AcknowledgedAtUtc!.Value - t.StartedAtUtc).TotalMinutes) : (double?)null;

        var resolutionTimes = await incidentsInRange.Where(i => i.ResolvedAtUtc != null)
            .Select(i => new { i.StartedAtUtc, i.ResolvedAtUtc })
            .ToListAsync(cancellationToken);
        var avgResolution = resolutionTimes.Count > 0 ? resolutionTimes.Average(t => (t.ResolvedAtUtc!.Value - t.StartedAtUtc).TotalMinutes) : (double?)null;

        var countByPeriod = (await incidentsInRange.Select(i => i.StartedAtUtc).ToListAsync(cancellationToken))
            .GroupBy(d => DateOnly.FromDateTime(d.UtcDateTime.Date))
            .Select(g => new PeriodIncidentCountDto(g.Key, g.Count()))
            .OrderBy(p => p.PeriodStart)
            .ToList();

        var escalationCount = await _db.EscalationOccurrences.AsNoTracking()
            .CountAsync(o => o.WorkspaceId == workspaceId && o.Status == EscalationOccurrenceStatus.Triggered &&
                              o.TriggeredAtUtc != null && o.TriggeredAtUtc >= fromUtc && o.TriggeredAtUtc <= toUtc, cancellationToken);

        var summary = new DashboardSummaryDto(activeIncidentCount, bySeverity, byStatus, byService, recentTimeline,
            openTaskCount, overdueTasks, currentResponders, avgAck, avgResolution, countByPeriod, escalationCount, byService);

        return Result.Success(summary);
    }

    private static (DateTimeOffset From, DateTimeOffset To) ResolveRange(DashboardRangeRequest range)
    {
        var now = DateTimeOffset.UtcNow;
        return range.Preset.ToLowerInvariant() switch
        {
            "last24hours" or "last24h" => (now.AddHours(-24), now),
            "last7days" or "last7d" => (now.AddDays(-7), now),
            "last30days" or "last30d" => (now.AddDays(-30), now),
            "custom" => (range.FromUtc ?? now.AddDays(-30), range.ToUtc ?? now),
            _ => (now.AddDays(-7), now)
        };
    }
}
