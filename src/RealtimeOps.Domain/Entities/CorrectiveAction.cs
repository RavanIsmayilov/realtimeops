using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class CorrectiveAction : Entity
{
    public Guid PostIncidentReviewId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid? OwnerUserId { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public Guid? ConvertedToTaskId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private CorrectiveAction() { }

    public CorrectiveAction(Guid postIncidentReviewId, string description, Guid? ownerUserId, DateTimeOffset? dueAtUtc)
    {
        PostIncidentReviewId = postIncidentReviewId;
        Description = description;
        OwnerUserId = ownerUserId;
        DueAtUtc = dueAtUtc;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkConverted(Guid taskId) => ConvertedToTaskId = taskId;
}
