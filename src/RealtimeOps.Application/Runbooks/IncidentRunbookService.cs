using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Runbooks;

public class IncidentRunbookService : IIncidentRunbookService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly ITimelineWriter _timelineWriter;
    private readonly IOutboxWriter _outbox;

    public IncidentRunbookService(IApplicationDbContext db, IWorkspaceAccessService access, ITimelineWriter timelineWriter, IOutboxWriter outbox)
    {
        _db = db;
        _access = access;
        _timelineWriter = timelineWriter;
        _outbox = outbox;
    }

    public async Task<Result<IReadOnlyList<IncidentRunbookDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);
        var runbooks = await _db.IncidentRunbooks.AsNoTracking().Include(r => r.Steps)
            .Where(r => r.IncidentId == incidentId).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<IncidentRunbookDto>>(runbooks.Select(ToDto).ToList());
    }

    public async Task<Result<IncidentRunbookDto>> AttachAsync(Guid incidentId, Guid actorUserId, Guid runbookId, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        var runbook = await _db.Runbooks.Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == runbookId && r.WorkspaceId == incident.WorkspaceId, cancellationToken);
        if (runbook is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Runbook not found."));

        var snapshot = IncidentRunbook.AttachFrom(runbook, incidentId, actorUserId);
        _db.IncidentRunbooks.Add(snapshot);

        await _timelineWriter.WriteAsync(incidentId, incident.WorkspaceId, TimelineEventType.RunbookAttached,
            $"Runbook attached: {runbook.Name}", new { runbook.Id, runbook.Name }, actorUserId, cancellationToken);

        var dto = ToDto(snapshot);
        Broadcast(incident.WorkspaceId, incidentId, dto);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(dto);
    }

    public async Task<Result<IncidentRunbookDto>> AssignStepAsync(Guid incidentRunbookStepId, Guid actorUserId, Guid? assigneeUserId, CancellationToken cancellationToken)
    {
        var step = await _db.IncidentRunbookSteps.FirstOrDefaultAsync(s => s.Id == incidentRunbookStepId, cancellationToken);
        if (step is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Runbook step not found."));

        var (incidentRunbook, incident) = await LoadContextAsync(step.IncidentRunbookId, cancellationToken);
        if (incidentRunbook is null || incident is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Runbook not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        step.Assign(assigneeUserId);

        var dto = ToDto(incidentRunbook);
        Broadcast(incident.WorkspaceId, incident.Id, dto);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(dto);
    }

    public async Task<Result<IncidentRunbookDto>> ChangeStepStateAsync(Guid incidentRunbookStepId, Guid actorUserId, ChangeRunbookStepStateRequest request, CancellationToken cancellationToken)
    {
        var step = await _db.IncidentRunbookSteps.FirstOrDefaultAsync(s => s.Id == incidentRunbookStepId, cancellationToken);
        if (step is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Runbook step not found."));

        var (incidentRunbook, incident) = await LoadContextAsync(step.IncidentRunbookId, cancellationToken);
        if (incidentRunbook is null || incident is null) return Result.Failure<IncidentRunbookDto>(Error.NotFound("Runbook not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        step.ChangeState(request.State, request.Reason);

        if (request.State == RunbookStepState.Completed)
        {
            await _timelineWriter.WriteAsync(incident.Id, incident.WorkspaceId, TimelineEventType.RunbookStepCompleted,
                $"Runbook step completed: {step.Title}", new { step.Id, step.Title }, actorUserId, cancellationToken);
        }

        var dto = ToDto(incidentRunbook);
        Broadcast(incident.WorkspaceId, incident.Id, dto, RealtimeEventNames.RunbookProgressChanged);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(dto);
    }

    private async Task<(IncidentRunbook? Runbook, Incident? Incident)> LoadContextAsync(Guid incidentRunbookId, CancellationToken cancellationToken)
    {
        var incidentRunbook = await _db.IncidentRunbooks.Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == incidentRunbookId, cancellationToken);
        if (incidentRunbook is null) return (null, null);
        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentRunbook.IncidentId, cancellationToken);
        return (incidentRunbook, incident);
    }

    private void Broadcast(Guid workspaceId, Guid incidentId, IncidentRunbookDto dto, string eventName = RealtimeEventNames.RunbookProgressChanged) =>
        _outbox.Enqueue(workspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incidentId}",
            EventName = eventName,
            Payload = dto
        });

    private static IncidentRunbookDto ToDto(IncidentRunbook r) => new(r.Id, r.IncidentId, r.SourceRunbookId, r.Name, r.Description,
        r.SourceVersionNumber, r.ProgressPercentage,
        r.Steps.Select(s => new IncidentRunbookStepDto(s.Id, s.Title, s.Instructions, s.IsRequired, s.DefaultOwnerRole,
            s.SortOrder, s.State, s.AssigneeUserId, s.SkipReason, s.StartedAtUtc, s.CompletedAtUtc)).ToList());
}
