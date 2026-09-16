using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class PostIncidentReview : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<CorrectiveAction> _correctiveActions = new();

    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public string? ExecutiveSummary { get; private set; }
    public string? CustomerImpact { get; private set; }
    public string? DetectionAnalysis { get; private set; }
    public string? ResponseAnalysis { get; private set; }
    public string? RootCauseDescription { get; private set; }
    public string? WhatWentWell { get; private set; }
    public string? WhatWentPoorly { get; private set; }
    public Guid? ReviewOwnerUserId { get; private set; }
    public PostIncidentReviewStatus Status { get; private set; } = PostIncidentReviewStatus.NotStarted;
    public DateTimeOffset? ReviewDueAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<CorrectiveAction> CorrectiveActions => _correctiveActions.AsReadOnly();

    private PostIncidentReview() { }

    public PostIncidentReview(Guid incidentId, Guid workspaceId, Guid? reviewOwnerUserId, DateTimeOffset? reviewDueAtUtc)
    {
        IncidentId = incidentId;
        WorkspaceId = workspaceId;
        ReviewOwnerUserId = reviewOwnerUserId;
        ReviewDueAtUtc = reviewDueAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void UpdateContent(string? executiveSummary, string? customerImpact, string? detectionAnalysis,
        string? responseAnalysis, string? rootCauseDescription, string? whatWentWell, string? whatWentPoorly)
    {
        ExecutiveSummary = executiveSummary;
        CustomerImpact = customerImpact;
        DetectionAnalysis = detectionAnalysis;
        ResponseAnalysis = responseAnalysis;
        RootCauseDescription = rootCauseDescription;
        WhatWentWell = whatWentWell;
        WhatWentPoorly = whatWentPoorly;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void AssignOwner(Guid? ownerUserId, DateTimeOffset? dueAtUtc)
    {
        ReviewOwnerUserId = ownerUserId;
        ReviewDueAtUtc = dueAtUtc;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(PostIncidentReviewStatus status)
    {
        Status = status;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public CorrectiveAction AddCorrectiveAction(string description, Guid? ownerUserId, DateTimeOffset? dueAtUtc)
    {
        var action = new CorrectiveAction(Id, description, ownerUserId, dueAtUtc);
        _correctiveActions.Add(action);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        return action;
    }
}
