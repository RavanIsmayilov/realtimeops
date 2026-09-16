namespace RealtimeOps.Application.Messages;

public sealed record IncidentMessageDto(Guid Id, Guid IncidentId, Guid AuthorUserId, string AuthorDisplayName, string Body,
    Guid? ReplyToMessageId, long EventSequence, bool IsDeleted, DateTimeOffset CreatedAtUtc, DateTimeOffset? EditedAtUtc);

public sealed record CreateMessageRequest(string Body, Guid? ReplyToMessageId);

public sealed record EditMessageRequest(string Body);
