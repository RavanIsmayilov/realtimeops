using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class Workspace : Entity, IAuditableEntity, IConcurrentEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public Guid OwnerUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    private Workspace() { }

    public Workspace(string name, string slug, Guid ownerUserId)
    {
        Name = name;
        Slug = slug;
        OwnerUserId = ownerUserId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Rename(string name)
    {
        Name = name;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void TransferOwnership(Guid newOwnerUserId)
    {
        OwnerUserId = newOwnerUserId;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
