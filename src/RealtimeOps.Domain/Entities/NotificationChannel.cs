using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class NotificationChannel : Entity, IAuditableEntity, IConcurrentEntity
{
    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public NotificationChannelType Type { get; private set; }
    public string? WebhookUrl { get; private set; }
    public string? EncryptedSecret { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    private NotificationChannel() { }

    public NotificationChannel(Guid workspaceId, string name, NotificationChannelType type, string? webhookUrl, string? encryptedSecret)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Type = type;
        WebhookUrl = webhookUrl;
        EncryptedSecret = encryptedSecret;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Update(string name, string? webhookUrl, string? encryptedSecret, bool isActive)
    {
        Name = name;
        WebhookUrl = webhookUrl;
        if (encryptedSecret is not null) EncryptedSecret = encryptedSecret;
        IsActive = isActive;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
