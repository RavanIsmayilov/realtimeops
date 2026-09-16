using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class AuditLog : Entity
{
    public Guid WorkspaceId { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string? RequestId { get; private set; }
    public string MetadataJson { get; private set; } = "{}";
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AuditLog() { }

    public AuditLog(Guid workspaceId, Guid? actorUserId, string action, string entityType, Guid entityId,
        string? requestId, string metadataJson)
    {
        WorkspaceId = workspaceId;
        ActorUserId = actorUserId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        RequestId = requestId;
        MetadataJson = metadataJson;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}
