namespace RealtimeOps.Application.Audit;

public sealed record AuditLogDto(Guid Id, Guid? ActorUserId, string? ActorDisplayName, string Action, string EntityType,
    Guid EntityId, string? RequestId, string MetadataJson, DateTimeOffset CreatedAtUtc);

public sealed record AuditLogFilterRequest(string? EntityType, Guid? ActorUserId, DateTimeOffset? FromUtc, DateTimeOffset? ToUtc, int Page = 1, int PageSize = 50);
