using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Reviews;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/incidents/{incidentId:guid}/review")]
public class ReviewsController : ApiControllerBase
{
    private readonly IPostIncidentReviewService _reviewService;

    public ReviewsController(IPostIncidentReviewService reviewService) => _reviewService = reviewService;

    [HttpGet]
    public async Task<ActionResult<PostIncidentReviewDto>> Get(Guid incidentId, CancellationToken cancellationToken) =>
        FromResult(await _reviewService.GetForIncidentAsync(incidentId, CurrentUserId, cancellationToken));

    [HttpPut("content")]
    public async Task<ActionResult<PostIncidentReviewDto>> UpdateContent(Guid incidentId, UpdateReviewContentRequest request, CancellationToken cancellationToken) =>
        FromResult(await _reviewService.UpdateContentAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPut("owner")]
    public async Task<ActionResult<PostIncidentReviewDto>> AssignOwner(Guid incidentId, AssignReviewOwnerRequest request, CancellationToken cancellationToken) =>
        FromResult(await _reviewService.AssignOwnerAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("status")]
    public async Task<ActionResult<PostIncidentReviewDto>> ChangeStatus(Guid incidentId, ChangeReviewStatusRequest request, CancellationToken cancellationToken) =>
        FromResult(await _reviewService.ChangeStatusAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("corrective-actions")]
    public async Task<ActionResult<PostIncidentReviewDto>> AddCorrectiveAction(Guid incidentId, AddCorrectiveActionRequest request, CancellationToken cancellationToken) =>
        FromResult(await _reviewService.AddCorrectiveActionAsync(incidentId, CurrentUserId, request, cancellationToken));

    [HttpPost("corrective-actions/{correctiveActionId:guid}/convert")]
    public async Task<ActionResult<Guid>> ConvertCorrectiveAction(Guid incidentId, Guid correctiveActionId, CancellationToken cancellationToken)
    {
        var result = await _reviewService.ConvertCorrectiveActionToTaskAsync(correctiveActionId, CurrentUserId, cancellationToken);
        return FromResult(result);
    }
}
