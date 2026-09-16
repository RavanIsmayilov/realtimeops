using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Reviews;

public class PostIncidentReviewService : IPostIncidentReviewService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IAuditWriter _audit;

    public PostIncidentReviewService(IApplicationDbContext db, IWorkspaceAccessService access, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _audit = audit;
    }

    public async Task<Result<PostIncidentReviewDto>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);
        var review = await GetOrCreateAsync(incidentId, cancellationToken);
        return review is null ? Result.Failure<PostIncidentReviewDto>(Error.NotFound("Incident not found.")) : Result.Success(ToDto(review));
    }

    public async Task<Result<PostIncidentReviewDto>> UpdateContentAsync(Guid incidentId, Guid actorUserId, UpdateReviewContentRequest request, CancellationToken cancellationToken)
    {
        var review = await RequireEditableAsync(incidentId, actorUserId, cancellationToken);
        if (review.IsFailure) return Result.Failure<PostIncidentReviewDto>(review.Error!);

        review.Value.UpdateContent(request.ExecutiveSummary, request.CustomerImpact, request.DetectionAnalysis,
            request.ResponseAnalysis, request.RootCauseDescription, request.WhatWentWell, request.WhatWentPoorly);

        _audit.Record(review.Value.WorkspaceId, "ReviewUpdated", nameof(PostIncidentReview), review.Value.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(review.Value));
    }

    public async Task<Result<PostIncidentReviewDto>> AssignOwnerAsync(Guid incidentId, Guid actorUserId, AssignReviewOwnerRequest request, CancellationToken cancellationToken)
    {
        var review = await RequireEditableAsync(incidentId, actorUserId, cancellationToken);
        if (review.IsFailure) return Result.Failure<PostIncidentReviewDto>(review.Error!);

        review.Value.AssignOwner(request.OwnerUserId, request.DueAtUtc);
        _audit.Record(review.Value.WorkspaceId, "ReviewOwnerAssigned", nameof(PostIncidentReview), review.Value.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(review.Value));
    }

    public async Task<Result<PostIncidentReviewDto>> ChangeStatusAsync(Guid incidentId, Guid actorUserId, ChangeReviewStatusRequest request, CancellationToken cancellationToken)
    {
        var review = await RequireEditableAsync(incidentId, actorUserId, cancellationToken);
        if (review.IsFailure) return Result.Failure<PostIncidentReviewDto>(review.Error!);

        review.Value.ChangeStatus(request.Status);
        _audit.Record(review.Value.WorkspaceId, "ReviewStatusChanged", nameof(PostIncidentReview), review.Value.Id, new { request.Status });
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(review.Value));
    }

    public async Task<Result<PostIncidentReviewDto>> AddCorrectiveActionAsync(Guid incidentId, Guid actorUserId, AddCorrectiveActionRequest request, CancellationToken cancellationToken)
    {
        var review = await RequireEditableAsync(incidentId, actorUserId, cancellationToken);
        if (review.IsFailure) return Result.Failure<PostIncidentReviewDto>(review.Error!);

        review.Value.AddCorrectiveAction(request.Description, request.OwnerUserId, request.DueAtUtc);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(review.Value));
    }

    public async Task<Result<Guid>> ConvertCorrectiveActionToTaskAsync(Guid correctiveActionId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var action = await _db.CorrectiveActions.FirstOrDefaultAsync(a => a.Id == correctiveActionId, cancellationToken);
        if (action is null) return Result.Failure<Guid>(Error.NotFound("Corrective action not found."));

        var review = await _db.PostIncidentReviews.FirstOrDefaultAsync(r => r.Id == action.PostIncidentReviewId, cancellationToken);
        if (review is null) return Result.Failure<Guid>(Error.NotFound("Review not found."));

        await _access.RequirePermissionAsync(review.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        var task = IncidentTask.Create(review.IncidentId, review.WorkspaceId, action.Description, "Corrective action from post-incident review.",
            IncidentTaskPriority.Medium, action.OwnerUserId, action.DueAtUtc, actorUserId);

        _db.IncidentTasks.Add(task);
        action.MarkConverted(task.Id);

        _audit.Record(review.WorkspaceId, "CorrectiveActionConverted", nameof(IncidentTask), task.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(task.Id);
    }

    private async Task<Result<PostIncidentReview>> RequireEditableAsync(Guid incidentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return Result.Failure<PostIncidentReview>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        if (incident.Status is not (IncidentStatus.Resolved or IncidentStatus.Closed))
            return Result.Failure<PostIncidentReview>(Error.Validation("Post-incident reviews are only available for resolved or closed incidents."));

        var review = await GetOrCreateAsync(incidentId, cancellationToken);
        return Result.Success(review!);
    }

    private async Task<PostIncidentReview?> GetOrCreateAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var review = await _db.PostIncidentReviews.Include(r => r.CorrectiveActions).FirstOrDefaultAsync(r => r.IncidentId == incidentId, cancellationToken);
        if (review is not null) return review;

        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return null;

        review = new PostIncidentReview(incidentId, incident.WorkspaceId, null, null);
        _db.PostIncidentReviews.Add(review);
        await _db.SaveChangesAsync(cancellationToken);
        return review;
    }

    private static PostIncidentReviewDto ToDto(PostIncidentReview r) => new(r.Id, r.IncidentId, r.ExecutiveSummary, r.CustomerImpact,
        r.DetectionAnalysis, r.ResponseAnalysis, r.RootCauseDescription, r.WhatWentWell, r.WhatWentPoorly, r.ReviewOwnerUserId,
        r.Status, r.ReviewDueAtUtc, r.CorrectiveActions.Select(a => new CorrectiveActionDto(a.Id, a.Description, a.OwnerUserId, a.DueAtUtc, a.ConvertedToTaskId)).ToList(), r.Version);
}
