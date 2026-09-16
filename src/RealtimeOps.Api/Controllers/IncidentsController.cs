using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Incidents;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Api.Controllers;

public class IncidentsController : ApiControllerBase
{
    private readonly IIncidentService _incidentService;

    public IncidentsController(IIncidentService incidentService) => _incidentService = incidentService;

    [HttpGet("~/api/v1/workspaces/{workspaceId:guid}/incidents")]
    public async Task<ActionResult<Application.Common.Models.PagedResult<IncidentSummaryDto>>> GetForWorkspace(
        Guid workspaceId, [FromQuery] IncidentStatus? status, [FromQuery] IncidentSeverity? severity, [FromQuery] Guid? serviceId,
        [FromQuery] Guid? assignedToUserId, [FromQuery] bool? activeOnly, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string sortBy = "startedAt", [FromQuery] bool sortDescending = true, CancellationToken cancellationToken = default)
    {
        var filter = new IncidentFilterRequest(status, severity, serviceId, assignedToUserId, activeOnly, page, pageSize, sortBy, sortDescending);
        return FromResult(await _incidentService.GetForWorkspaceAsync(workspaceId, CurrentUserId, filter, cancellationToken));
    }

    [HttpPost("~/api/v1/workspaces/{workspaceId:guid}/incidents")]
    public async Task<ActionResult<IncidentDto>> Create(Guid workspaceId, CreateIncidentRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpGet("{incidentId:guid}")]
    public async Task<ActionResult<IncidentDto>> GetById(Guid incidentId, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.GetByIdAsync(incidentId, CurrentUserId, cancellationToken));

    [HttpPut("{incidentId:guid}/details")]
    public async Task<ActionResult<IncidentDto>> UpdateDetails(Guid incidentId, UpdateIncidentDetailsRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.UpdateDetailsAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("{incidentId:guid}/status")]
    public async Task<ActionResult<IncidentDto>> ChangeStatus(Guid incidentId, ChangeIncidentStatusRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.ChangeStatusAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("{incidentId:guid}/severity")]
    public async Task<ActionResult<IncidentDto>> ChangeSeverity(Guid incidentId, ChangeIncidentSeverityRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.ChangeSeverityAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("{incidentId:guid}/commander/{commanderUserId:guid}")]
    public async Task<ActionResult<IncidentDto>> AssignCommander(Guid incidentId, Guid commanderUserId, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.AssignCommanderAsync(incidentId, CurrentUserId, commanderUserId, cancellationToken));

    [HttpPost("{incidentId:guid}/responders")]
    public async Task<ActionResult<IncidentDto>> AddResponder(Guid incidentId, AddResponderRequest request, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.AddResponderAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpDelete("{incidentId:guid}/responders/{responderUserId:guid}")]
    public async Task<ActionResult<IncidentDto>> RemoveResponder(Guid incidentId, Guid responderUserId, CancellationToken cancellationToken) =>
        FromResult(await _incidentService.RemoveResponderAsync(incidentId, CurrentUserId, responderUserId, cancellationToken));
}
