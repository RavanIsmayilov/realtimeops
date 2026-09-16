using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Runbooks;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/[controller]")]
public class RunbooksController : ApiControllerBase
{
    private readonly IRunbookService _runbookService;

    public RunbooksController(IRunbookService runbookService) => _runbookService = runbookService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RunbookDto>>> GetAll(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _runbookService.GetAllAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpGet("{runbookId:guid}")]
    public async Task<ActionResult<RunbookDto>> GetById(Guid workspaceId, Guid runbookId, CancellationToken cancellationToken) =>
        FromResult(await _runbookService.GetByIdAsync(workspaceId, runbookId, CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<RunbookDto>> Create(Guid workspaceId, CreateRunbookRequest request, CancellationToken cancellationToken) =>
        FromResult(await _runbookService.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPut("{runbookId:guid}")]
    public async Task<ActionResult<RunbookDto>> Update(Guid workspaceId, Guid runbookId, UpdateRunbookRequest request, CancellationToken cancellationToken) =>
        FromResult(await _runbookService.UpdateAsync(workspaceId, runbookId, CurrentUserId, request, cancellationToken));
}

[Route("api/v1/incidents/{incidentId:guid}/runbooks")]
public class IncidentRunbooksController : ApiControllerBase
{
    private readonly IIncidentRunbookService _incidentRunbookService;

    public IncidentRunbooksController(IIncidentRunbookService incidentRunbookService) => _incidentRunbookService = incidentRunbookService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncidentRunbookDto>>> GetForIncident(Guid incidentId, CancellationToken cancellationToken) =>
        FromResult(await _incidentRunbookService.GetForIncidentAsync(incidentId, CurrentUserId, cancellationToken));

    [HttpPost("{runbookId:guid}")]
    public async Task<ActionResult<IncidentRunbookDto>> Attach(Guid incidentId, Guid runbookId, CancellationToken cancellationToken) =>
        FromResult(await _incidentRunbookService.AttachAsync(incidentId, CurrentUserId, runbookId, cancellationToken));

    [HttpPost("steps/{stepId:guid}/assign/{assigneeUserId:guid?}")]
    public async Task<ActionResult<IncidentRunbookDto>> AssignStep(Guid incidentId, Guid stepId, Guid? assigneeUserId, CancellationToken cancellationToken) =>
        FromResult(await _incidentRunbookService.AssignStepAsync(stepId, CurrentUserId, assigneeUserId, cancellationToken));

    [HttpPost("steps/{stepId:guid}/state")]
    public async Task<ActionResult<IncidentRunbookDto>> ChangeStepState(Guid incidentId, Guid stepId, ChangeRunbookStepStateRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentRunbookService.ChangeStepStateAsync(stepId, CurrentUserId, request, cancellationToken));
}
