using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Messages;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/incidents/{incidentId:guid}/messages")]
public class IncidentMessagesController : ApiControllerBase
{
    private readonly IIncidentMessageService _messageService;

    public IncidentMessagesController(IIncidentMessageService messageService) => _messageService = messageService;

    [HttpGet]
    public async Task<ActionResult<CursorPageResult<IncidentMessageDto>>> GetForIncident(Guid incidentId,
        [FromQuery] string? cursor, [FromQuery] int limit = 50, CancellationToken cancellationToken = default) =>
        FromResult(await _messageService.GetForIncidentAsync(incidentId, CurrentUserId, new CursorPageRequest(cursor, limit), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<IncidentMessageDto>> Create(Guid incidentId, CreateMessageRequest request, CancellationToken cancellationToken) =>
        FromResult(await _messageService.CreateAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPut("{messageId:guid}")]
    public async Task<ActionResult<IncidentMessageDto>> Edit(Guid incidentId, Guid messageId, EditMessageRequest request, CancellationToken cancellationToken) =>
        FromResult(await _messageService.EditAsync(messageId, CurrentUserId, request, cancellationToken));

    [HttpDelete("{messageId:guid}")]
    public async Task<IActionResult> Delete(Guid incidentId, Guid messageId, CancellationToken cancellationToken) =>
        FromResult(await _messageService.DeleteAsync(messageId, CurrentUserId, cancellationToken));
}
