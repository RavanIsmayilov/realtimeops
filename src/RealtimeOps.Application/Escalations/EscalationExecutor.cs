using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Escalations;

public class EscalationExecutor : IEscalationExecutor
{
    private readonly IApplicationDbContext _db;
    private readonly ITimelineWriter _timelineWriter;
    private readonly IOutboxWriter _outbox;

    public EscalationExecutor(IApplicationDbContext db, ITimelineWriter timelineWriter, IOutboxWriter outbox)
    {
        _db = db;
        _timelineWriter = timelineWriter;
        _outbox = outbox;
    }

    public async Task ExecuteAsync(Guid escalationOccurrenceId, CancellationToken cancellationToken)
    {
        var occurrence = await _db.EscalationOccurrences.FirstOrDefaultAsync(o => o.Id == escalationOccurrenceId, cancellationToken);
        if (occurrence is null || occurrence.Status != EscalationOccurrenceStatus.Pending) return;

        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == occurrence.IncidentId, cancellationToken);
        if (incident is null) return;

        if (incident.AcknowledgedAtUtc is not null)
        {
            occurrence.Cancel();
            await _db.SaveChangesAsync(cancellationToken);
            return;
        }

        var level = await _db.EscalationLevels.FirstOrDefaultAsync(l => l.Id == occurrence.EscalationLevelId, cancellationToken);
        if (level is null) return;

        var recipients = new HashSet<Guid>();

        if (level.TargetRoles.Count > 0)
        {
            var roleUsers = await _db.WorkspaceMembers.AsNoTracking()
                .Where(m => m.WorkspaceId == incident.WorkspaceId && m.IsActive && level.TargetRoles.Contains(m.Role))
                .Select(m => m.UserId)
                .ToListAsync(cancellationToken);
            foreach (var id in roleUsers) recipients.Add(id);
        }

        if (level.TargetTeamId.HasValue)
        {
            var teamUsers = await _db.TeamMembers.AsNoTracking()
                .Where(m => m.TeamId == level.TargetTeamId.Value)
                .Select(m => m.UserId)
                .ToListAsync(cancellationToken);
            foreach (var id in teamUsers) recipients.Add(id);
        }

        foreach (var userId in recipients)
        {
            _db.NotificationDeliveries.Add(new NotificationDelivery(
                incident.WorkspaceId, incident.Id, userId, null, NotificationEventType.EscalationTriggered,
                $"{{\"incidentId\":\"{incident.Id}\",\"incidentNumber\":\"{incident.IncidentNumber}\",\"levelOrder\":{level.Order}}}",
                $"escalation:{occurrence.Id}:inapp:{userId}"));
        }

        foreach (var channelId in level.NotificationChannelIds)
        {
            _db.NotificationDeliveries.Add(new NotificationDelivery(
                incident.WorkspaceId, incident.Id, null, channelId, NotificationEventType.EscalationTriggered,
                $"{{\"incidentId\":\"{incident.Id}\",\"incidentNumber\":\"{incident.IncidentNumber}\",\"levelOrder\":{level.Order}}}",
                $"escalation:{occurrence.Id}:channel:{channelId}"));
        }

        occurrence.MarkTriggered();

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.EscalationTriggered,
            $"Escalation level {level.Order} triggered.", new { level.Order, RecipientCount = recipients.Count },
            null, cancellationToken);

        _outbox.Enqueue(incident.WorkspaceId, OutboxMessageTypes.EscalationEvent, new
        {
            IncidentId = incident.Id,
            EscalationOccurrenceId = occurrence.Id,
            LevelOrder = level.Order
        });

        _outbox.Enqueue(incident.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incident.Id}",
            EventName = RealtimeEventNames.EscalationTriggered,
            Payload = new { OccurrenceId = occurrence.Id, incident.Id, level.Order }
        });

        if (level.RepeatPolicy == EscalationRepeatPolicy.RepeatUntilAcknowledged)
        {
            var nextDue = DateTimeOffset.UtcNow.Add(level.Delay);
            _db.EscalationOccurrences.Add(new EscalationOccurrence(
                incident.Id, incident.WorkspaceId, occurrence.EscalationPolicyId, level.Id, level.Order,
                occurrence.RepeatIndex + 1, nextDue));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
