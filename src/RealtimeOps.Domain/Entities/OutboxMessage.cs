using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class OutboxMessage : Entity
{
    public Guid? WorkspaceId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = "{}";
    public OutboxMessageStatus Status { get; private set; } = OutboxMessageStatus.Pending;
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    private OutboxMessage() { }

    public OutboxMessage(Guid? workspaceId, string type, string payloadJson)
    {
        WorkspaceId = workspaceId;
        Type = type;
        PayloadJson = payloadJson;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkProcessing(TimeSpan lockDuration)
    {
        Status = OutboxMessageStatus.Processing;
        LockedUntilUtc = DateTimeOffset.UtcNow.Add(lockDuration);
    }

    public void MarkProcessed()
    {
        Status = OutboxMessageStatus.Processed;
        ProcessedAtUtc = DateTimeOffset.UtcNow;
        LockedUntilUtc = null;
    }

    public void MarkFailed(string error, int maxAttempts, TimeSpan backoff)
    {
        AttemptCount++;
        LastError = error;
        LockedUntilUtc = null;
        if (AttemptCount >= maxAttempts)
        {
            Status = OutboxMessageStatus.DeadLettered;
            NextAttemptAtUtc = null;
        }
        else
        {
            Status = OutboxMessageStatus.Failed;
            NextAttemptAtUtc = DateTimeOffset.UtcNow.Add(backoff);
        }
    }

    public void ResetForRetry()
    {
        Status = OutboxMessageStatus.Pending;
        LockedUntilUtc = null;
    }
}
