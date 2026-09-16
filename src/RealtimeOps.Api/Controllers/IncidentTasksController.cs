using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Tasks;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/incidents/{incidentId:guid}/tasks")]
public class IncidentTasksController : ApiControllerBase
{
    private readonly IIncidentTaskService _taskService;

    public IncidentTasksController(IIncidentTaskService taskService) => _taskService = taskService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncidentTaskDto>>> GetForIncident(Guid incidentId,
        [FromQuery] IncidentTaskStatus? status, [FromQuery] IncidentTaskPriority? priority, [FromQuery] Guid? assigneeUserId,
        CancellationToken cancellationToken) =>
        FromResult(await _taskService.GetForIncidentAsync(incidentId, CurrentUserId, new TaskFilterRequest(status, priority, assigneeUserId), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<IncidentTaskDto>> Create(Guid incidentId, CreateIncidentTaskRequest request, CancellationToken cancellationToken) =>
        FromResult(await _taskService.CreateAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPut("{taskId:guid}")]
    public async Task<ActionResult<IncidentTaskDto>> Update(Guid incidentId, Guid taskId, UpdateIncidentTaskRequest request, CancellationToken cancellationToken) =>
        FromResult(await _taskService.UpdateAsync(taskId, CurrentUserId, request, cancellationToken));

    [HttpPost("{taskId:guid}/assign/{assigneeUserId:guid?}")]
    public async Task<ActionResult<IncidentTaskDto>> Assign(Guid incidentId, Guid taskId, Guid? assigneeUserId, CancellationToken cancellationToken) =>
        FromResult(await _taskService.AssignAsync(taskId, CurrentUserId, assigneeUserId, cancellationToken));

    [HttpPost("{taskId:guid}/status")]
    public async Task<ActionResult<IncidentTaskDto>> ChangeStatus(Guid incidentId, Guid taskId, ChangeTaskStatusRequest request, CancellationToken cancellationToken) =>
        FromResult(await _taskService.ChangeStatusAsync(taskId, CurrentUserId, request, cancellationToken));
}
