using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Escalations;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/escalation-policies")]
public class EscalationPoliciesController : ApiControllerBase
{
    private readonly IEscalationPolicyService _escalationPolicyService;

    public EscalationPoliciesController(IEscalationPolicyService escalationPolicyService) => _escalationPolicyService = escalationPolicyService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EscalationPolicyDto>>> GetAll(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _escalationPolicyService.GetAllAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<EscalationPolicyDto>> Create(Guid workspaceId, CreateEscalationPolicyRequest request, CancellationToken cancellationToken) =>
        FromResult(await _escalationPolicyService.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPut("{policyId:guid}")]
    public async Task<ActionResult<EscalationPolicyDto>> Update(Guid workspaceId, Guid policyId, UpdateEscalationPolicyRequest request, CancellationToken cancellationToken) =>
        FromResult(await _escalationPolicyService.UpdateAsync(workspaceId, policyId, CurrentUserId, request, cancellationToken));
}

[Route("api/v1/incidents/{incidentId:guid}/escalations")]
public class IncidentEscalationsController : ApiControllerBase
{
    private readonly IEscalationPolicyService _escalationPolicyService;

    public IncidentEscalationsController(IEscalationPolicyService escalationPolicyService) => _escalationPolicyService = escalationPolicyService;

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<EscalationHistoryEntryDto>>> GetHistory(Guid incidentId, CancellationToken cancellationToken) =>
        FromResult(await _escalationPolicyService.GetHistoryForIncidentAsync(incidentId, CurrentUserId, cancellationToken));

    [HttpPost("levels/{escalationLevelId:guid}/trigger")]
    public async Task<IActionResult> TriggerManual(Guid incidentId, Guid escalationLevelId, CancellationToken cancellationToken) =>
        FromResult(await _escalationPolicyService.TriggerManualEscalationAsync(incidentId, CurrentUserId, escalationLevelId, cancellationToken));
}
