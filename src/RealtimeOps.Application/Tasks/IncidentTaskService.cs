using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Tasks;

public class IncidentTaskService : IIncidentTaskService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly ITimelineWriter _timelineWriter;
    private readonly IOutboxWriter _outbox;
    private readonly IAuditWriter _audit;

    public IncidentTaskService(IApplicationDbContext db, IWorkspaceAccessService access, ITimelineWriter timelineWriter, IOutboxWriter outbox, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _timelineWriter = timelineWriter;
        _outbox = outbox;
        _audit = audit;
    }

    public async Task<Result<IReadOnlyList<IncidentTaskDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, TaskFilterRequest filter, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);

        var query = _db.IncidentTasks.AsNoTracking().Where(t => t.IncidentId == incidentId);
        if (filter.Status.HasValue) query = query.Where(t => t.Status == filter.Status.Value);
        if (filter.Priority.HasValue) query = query.Where(t => t.Priority == filter.Priority.Value);
        if (filter.AssigneeUserId.HasValue) query = query.Where(t => t.AssigneeUserId == filter.AssigneeUserId.Value);

        var tasks = await query.OrderByDescending(t => t.Priority).ThenBy(t => t.CreatedAtUtc).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<IncidentTaskDto>>(tasks.Select(ToDto).ToList());
    }

    public async Task<Result<IncidentTaskDto>> CreateAsync(Guid incidentId, Guid actorUserId, CreateIncidentTaskRequest request, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentTaskDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        var task = IncidentTask.Create(incidentId, incident.WorkspaceId, request.Title, request.Description, request.Priority, request.AssigneeUserId, request.DueAtUtc, actorUserId);
        _db.IncidentTasks.Add(task);

        await _timelineWriter.WriteAsync(incidentId, incident.WorkspaceId, TimelineEventType.TaskCreated,
            $"Task created: {task.Title}", new { task.Id, task.Title }, actorUserId, cancellationToken);

        _audit.Record(incident.WorkspaceId, "TaskCreated", nameof(IncidentTask), task.Id);

        Broadcast(incident.WorkspaceId, incidentId, RealtimeEventNames.TaskCreated, ToDto(task));
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(task));
    }

    public async Task<Result<IncidentTaskDto>> UpdateAsync(Guid taskId, Guid actorUserId, UpdateIncidentTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await _db.IncidentTasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null) return Result.Failure<IncidentTaskDto>(Error.NotFound("Task not found."));

        await _access.RequirePermissionAsync(task.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        if (task.Version != request.Version)
            return Result.Failure<IncidentTaskDto>(Error.Conflict("This task was modified by someone else. Reload and try again."));

        task.Update(request.Title, request.Description, request.Priority, request.DueAtUtc);

        Broadcast(task.WorkspaceId, task.IncidentId, RealtimeEventNames.TaskUpdated, ToDto(task));
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(task));
    }

    public async Task<Result<IncidentTaskDto>> AssignAsync(Guid taskId, Guid actorUserId, Guid? assigneeUserId, CancellationToken cancellationToken)
    {
        var task = await _db.IncidentTasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null) return Result.Failure<IncidentTaskDto>(Error.NotFound("Task not found."));

        await _access.RequirePermissionAsync(task.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);
        if (assigneeUserId.HasValue) await _access.RequireMembershipAsync(task.WorkspaceId, assigneeUserId.Value, cancellationToken);

        task.Assign(assigneeUserId);

        if (assigneeUserId.HasValue)
        {
            _db.NotificationDeliveries.Add(new NotificationDelivery(
                task.WorkspaceId, task.IncidentId, assigneeUserId, null, NotificationEventType.TaskAssigned,
                $"{{\"taskId\":\"{task.Id}\",\"title\":\"{task.Title}\"}}", $"task-assigned:{task.Id}:{assigneeUserId}"));
        }

        Broadcast(task.WorkspaceId, task.IncidentId, RealtimeEventNames.TaskUpdated, ToDto(task));
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(task));
    }

    public async Task<Result<IncidentTaskDto>> ChangeStatusAsync(Guid taskId, Guid actorUserId, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var task = await _db.IncidentTasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null) return Result.Failure<IncidentTaskDto>(Error.NotFound("Task not found."));

        await _access.RequirePermissionAsync(task.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        if (task.Version != request.Version)
            return Result.Failure<IncidentTaskDto>(Error.Conflict("This task was modified by someone else. Reload and try again."));

        task.ChangeStatus(request.Status, actorUserId, request.Reason);

        if (request.Status == IncidentTaskStatus.Completed)
        {
            await _timelineWriter.WriteAsync(task.IncidentId, task.WorkspaceId, TimelineEventType.TaskCompleted,
                $"Task completed: {task.Title}", new { task.Id, task.Title }, actorUserId, cancellationToken);
        }

        _audit.Record(task.WorkspaceId, "TaskStatusChanged", nameof(IncidentTask), task.Id, new { NewStatus = request.Status });

        var eventName = request.Status == IncidentTaskStatus.Completed ? RealtimeEventNames.TaskCompleted : RealtimeEventNames.TaskUpdated;
        Broadcast(task.WorkspaceId, task.IncidentId, eventName, ToDto(task));
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(task));
    }

    private void Broadcast(Guid workspaceId, Guid incidentId, string eventName, IncidentTaskDto dto) =>
        _outbox.Enqueue(workspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incidentId}",
            EventName = eventName,
            Payload = dto
        });

    private static IncidentTaskDto ToDto(IncidentTask t) => new(t.Id, t.IncidentId, t.Title, t.Description, t.Status, t.Priority,
        t.AssigneeUserId, t.DueAtUtc, t.CreatedByUserId, t.CompletedByUserId, t.BlockedReason, t.CancellationReason,
        t.CreatedAtUtc, t.UpdatedAtUtc, t.CompletedAtUtc, t.Version);
}
