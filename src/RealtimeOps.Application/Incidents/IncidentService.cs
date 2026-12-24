using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Application.Escalations;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.StateMachines;

namespace RealtimeOps.Application.Incidents;

public class IncidentService : IIncidentService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IIncidentNumberGenerator _numberGenerator;
    private readonly ITimelineWriter _timelineWriter;
    private readonly IEscalationScheduler _escalationScheduler;
    private readonly IOutboxWriter _outbox;
    private readonly IAuditWriter _audit;

    public IncidentService(IApplicationDbContext db, IWorkspaceAccessService access, IIncidentNumberGenerator numberGenerator,
        ITimelineWriter timelineWriter, IEscalationScheduler escalationScheduler, IOutboxWriter outbox, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _numberGenerator = numberGenerator;
        _timelineWriter = timelineWriter;
        _escalationScheduler = escalationScheduler;
        _outbox = outbox;
        _audit = audit;
    }

    public async Task<Result<IncidentDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateIncidentRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.CreateIncident, cancellationToken);

        var now = DateTimeOffset.UtcNow;

        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);

        var number = await _numberGenerator.NextAsync(workspaceId, now.Year, cancellationToken);

        var incident = Incident.Create(workspaceId, number, request.Title, request.Description, request.Severity,
            actorUserId, request.DetectionSource, request.AffectedServiceIds, request.DetectedAtUtc);

        incident.AddResponder(actorUserId, ResponderRole.IncidentCommander);
        incident.AssignCommander(actorUserId);

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync(cancellationToken);

        await _timelineWriter.WriteAsync(incident.Id, workspaceId, TimelineEventType.IncidentCreated,
            $"Incident {incident.IncidentNumber} reported: {incident.Title}", new { incident.Severity }, actorUserId, cancellationToken);

        await _escalationScheduler.ScheduleForIncidentAsync(incident.Id, cancellationToken);

        _audit.Record(workspaceId, "IncidentCreated", nameof(Incident), incident.Id, new { incident.IncidentNumber, incident.Severity });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        _outbox.Enqueue(workspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"workspace:{workspaceId}",
            EventName = RealtimeEventNames.IncidentCreated,
            Payload = dto
        });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> GetByIdAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        return incident is null ? Result.Failure<IncidentDto>(Error.NotFound("Incident not found.")) : Result.Success(await BuildDtoAsync(incident, cancellationToken));
    }

    public async Task<Result<PagedResult<IncidentSummaryDto>>> GetForWorkspaceAsync(Guid workspaceId, Guid userId, IncidentFilterRequest filter, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);

        var query = _db.Incidents.AsNoTracking().Where(i => i.WorkspaceId == workspaceId);

        if (filter.Status.HasValue) query = query.Where(i => i.Status == filter.Status.Value);
        if (filter.Severity.HasValue) query = query.Where(i => i.Severity == filter.Severity.Value);
        if (filter.ActiveOnly == true) query = query.Where(i => i.Status != IncidentStatus.Closed && i.Status != IncidentStatus.Cancelled);
        if (filter.AssignedToUserId.HasValue)
            query = query.Where(i => i.Responders.Any(r => r.UserId == filter.AssignedToUserId.Value && r.LeftAtUtc == null));
        if (filter.ServiceId.HasValue)
            query = query.Where(i => i.AffectedServices.Any(s => s.ServiceId == filter.ServiceId.Value));

        query = filter.SortBy.ToLowerInvariant() switch
        {
            "severity" => filter.SortDescending ? query.OrderByDescending(i => i.Severity) : query.OrderBy(i => i.Severity),
            "status" => filter.SortDescending ? query.OrderByDescending(i => i.Status) : query.OrderBy(i => i.Status),
            _ => filter.SortDescending ? query.OrderByDescending(i => i.StartedAtUtc) : query.OrderBy(i => i.StartedAtUtc)
        };

        var total = await query.CountAsync(cancellationToken);
        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new IncidentSummaryDto(i.Id, i.IncidentNumber, i.Title, i.Severity, i.Status, i.IncidentCommanderUserId, i.StartedAtUtc, i.ResolvedAtUtc))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResult<IncidentSummaryDto>(items, page, pageSize, total));
    }

    public async Task<Result<IncidentDto>> UpdateDetailsAsync(Guid incidentId, Guid actorUserId, UpdateIncidentDetailsRequest request, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        incident.UpdateDetails(request.Title, request.Description, request.CustomerImpactSummary, request.InternalSummary);
        incident.SetAffectedServices(request.AffectedServiceIds);

        _audit.Record(incident.WorkspaceId, "IncidentDetailsUpdated", nameof(Incident), incident.Id);

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.IncidentUpdated);
        await _db.SaveChangesAsync(cancellationToken);
        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> ChangeStatusAsync(Guid incidentId, Guid actorUserId, ChangeIncidentStatusRequest request, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        if (incident.Version != request.Version)
            return Result.Failure<IncidentDto>(Error.Conflict("This incident was modified by someone else. Reload and try again."));

        if (!IncidentStateMachine.CanTransition(incident.Status, request.Status))
            return Result.Failure<IncidentDto>(Error.Validation($"Cannot transition from {incident.Status} to {request.Status}."));

        var previousStatus = incident.Status;
        incident.ChangeStatus(request.Status, actorUserId, request.ResolutionSummary, request.FinalSummary, request.CancellationReason);

        var eventType = request.Status switch
        {
            IncidentStatus.Resolved => TimelineEventType.IncidentResolved,
            IncidentStatus.Closed => TimelineEventType.IncidentClosed,
            _ when IncidentStateMachine.IsReopen(previousStatus, request.Status) => TimelineEventType.IncidentReopened,
            _ => TimelineEventType.StatusChanged
        };

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, eventType,
            $"Status changed from {previousStatus} to {request.Status}.", new { From = previousStatus, To = request.Status }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "IncidentStatusChanged", nameof(Incident), incident.Id, new { From = previousStatus, To = request.Status });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.IncidentStatusChanged);
        await _db.SaveChangesAsync(cancellationToken);

        if (request.Status is IncidentStatus.Resolved or IncidentStatus.Cancelled or IncidentStatus.Closed)
            await _escalationScheduler.CancelForIncidentAsync(incident.Id, cancellationToken);

        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> ChangeSeverityAsync(Guid incidentId, Guid actorUserId, ChangeIncidentSeverityRequest request, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ChangeIncidentSeverity, cancellationToken);

        if (incident.Version != request.Version)
            return Result.Failure<IncidentDto>(Error.Conflict("This incident was modified by someone else. Reload and try again."));

        var previous = incident.Severity;
        incident.ChangeSeverity(request.Severity, actorUserId);

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.SeverityChanged,
            $"Severity changed from {previous} to {request.Severity}.", new { From = previous, To = request.Severity }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "IncidentSeverityChanged", nameof(Incident), incident.Id, new { From = previous, To = request.Severity });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.IncidentSeverityChanged);
        await _db.SaveChangesAsync(cancellationToken);

        if (request.Severity < previous)
            await _escalationScheduler.ScheduleForIncidentAsync(incident.Id, cancellationToken);

        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> AssignCommanderAsync(Guid incidentId, Guid actorUserId, Guid commanderUserId, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);
        await _access.RequireMembershipAsync(incident.WorkspaceId, commanderUserId, cancellationToken);

        incident.AssignCommander(commanderUserId);
        incident.AddResponder(commanderUserId, ResponderRole.IncidentCommander);

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.CommanderAssigned,
            "Incident commander assigned.", new { commanderUserId }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "CommanderAssigned", nameof(Incident), incident.Id, new { commanderUserId });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.ResponderAssignmentChanged);
        await _db.SaveChangesAsync(cancellationToken);
        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> AddResponderAsync(Guid incidentId, Guid actorUserId, AddResponderRequest request, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);
        await _access.RequireMembershipAsync(incident.WorkspaceId, request.UserId, cancellationToken);

        incident.AddResponder(request.UserId, request.Role);

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.ResponderJoined,
            "A responder joined the incident.", new { request.UserId, request.Role }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "ResponderAdded", nameof(Incident), incident.Id, new { request.UserId, request.Role });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.ResponderJoined);
        await _db.SaveChangesAsync(cancellationToken);
        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    public async Task<Result<IncidentDto>> RemoveResponderAsync(Guid incidentId, Guid actorUserId, Guid responderUserId, CancellationToken cancellationToken)
    {
        var incident = await LoadIncidentAsync(incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        incident.RemoveResponder(responderUserId);

        await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.ResponderLeft,
            "A responder left the incident.", new { responderUserId }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "ResponderRemoved", nameof(Incident), incident.Id, new { responderUserId });

        var dto = await BuildDtoAsync(incident, cancellationToken);
        BroadcastIncidentUpdate(incident, dto, RealtimeEventNames.ResponderLeft);
        await _db.SaveChangesAsync(cancellationToken);
        // The save changed the version, and the next change needs the new one.
        return Result.Success(dto with { Version = incident.Version });
    }

    private void BroadcastIncidentUpdate(Incident incident, IncidentDto dto, string eventName)
    {
        _outbox.Enqueue(incident.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incident.Id}",
            EventName = eventName,
            Payload = dto
        });
        _outbox.Enqueue(incident.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"workspace:{incident.WorkspaceId}",
            EventName = eventName,
            Payload = dto
        });
    }

    private Task<Incident?> LoadIncidentAsync(Guid incidentId, CancellationToken cancellationToken) =>
        _db.Incidents.Include(i => i.Responders).Include(i => i.AffectedServices)
            .FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);

    private async Task<IncidentDto> BuildDtoAsync(Incident incident, CancellationToken cancellationToken)
    {
        var responderUserIds = incident.Responders.Select(r => r.UserId).ToList();
        var users = await _db.Users.AsNoTracking().Where(u => responderUserIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

        var responders = incident.Responders
            .Select(r => new IncidentResponderDto(r.Id, r.UserId, users.GetValueOrDefault(r.UserId, "Unknown"), r.Role, r.JoinedAtUtc, r.LeftAtUtc))
            .ToList();

        return new IncidentDto(incident.Id, incident.IncidentNumber, incident.Title, incident.Description, incident.Severity,
            incident.Status, incident.IncidentCommanderUserId, incident.DetectionSource, incident.CustomerImpactSummary,
            incident.InternalSummary, incident.ResolutionSummary, incident.FinalSummary, incident.CancellationReason,
            incident.StartedAtUtc, incident.DetectedAtUtc, incident.AcknowledgedAtUtc, incident.ResolvedAtUtc, incident.ClosedAtUtc,
            incident.CreatedByUserId, incident.CreatedAtUtc, incident.UpdatedAtUtc, incident.Version, incident.LastEventSequence,
            incident.AffectedServices.Select(s => s.ServiceId).ToList(), responders);
    }
}
