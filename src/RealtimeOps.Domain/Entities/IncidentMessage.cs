using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class IncidentMessage : Entity
{
    public const int MaxBodyLength = 4000;

    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public Guid? ReplyToMessageId { get; private set; }
    public long EventSequence { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? EditedAtUtc { get; private set; }

    private IncidentMessage() { }

    public IncidentMessage(Guid incidentId, Guid workspaceId, Guid authorUserId, string body, Guid? replyToMessageId, long eventSequence)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Message body cannot be empty.", nameof(body));
        if (body.Length > MaxBodyLength) throw new ArgumentException($"Message body exceeds {MaxBodyLength} characters.", nameof(body));

        IncidentId = incidentId;
        WorkspaceId = workspaceId;
        AuthorUserId = authorUserId;
        Body = body;
        ReplyToMessageId = replyToMessageId;
        EventSequence = eventSequence;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public bool CanEdit(Guid requestingUserId, bool isModerator, TimeSpan editWindow) =>
        !IsDeleted && (isModerator || (AuthorUserId == requestingUserId && DateTimeOffset.UtcNow - CreatedAtUtc <= editWindow));

    public void Edit(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Message body cannot be empty.", nameof(body));
        if (body.Length > MaxBodyLength) throw new ArgumentException($"Message body exceeds {MaxBodyLength} characters.", nameof(body));
        Body = body;
        EditedAtUtc = DateTimeOffset.UtcNow;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        Body = string.Empty;
        EditedAtUtc = DateTimeOffset.UtcNow;
    }
}
