using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Reviews;

public interface IPostIncidentReviewService
{
    Task<Result<PostIncidentReviewDto>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task<Result<PostIncidentReviewDto>> UpdateContentAsync(Guid incidentId, Guid actorUserId, UpdateReviewContentRequest request, CancellationToken cancellationToken);
    Task<Result<PostIncidentReviewDto>> AssignOwnerAsync(Guid incidentId, Guid actorUserId, AssignReviewOwnerRequest request, CancellationToken cancellationToken);
    Task<Result<PostIncidentReviewDto>> ChangeStatusAsync(Guid incidentId, Guid actorUserId, ChangeReviewStatusRequest request, CancellationToken cancellationToken);
    Task<Result<PostIncidentReviewDto>> AddCorrectiveActionAsync(Guid incidentId, Guid actorUserId, AddCorrectiveActionRequest request, CancellationToken cancellationToken);
    Task<Result<Guid>> ConvertCorrectiveActionToTaskAsync(Guid correctiveActionId, Guid actorUserId, CancellationToken cancellationToken);
}
