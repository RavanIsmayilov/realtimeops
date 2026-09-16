using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class User : Entity, IAuditableEntity
{
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = "UTC";
    public string? AvatarColor { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private User() { }

    public User(Guid id, string email, string displayName)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
        AvatarColor = GenerateAvatarColor(displayName);
    }

    public void UpdateProfile(string displayName, string timeZoneId)
    {
        DisplayName = displayName;
        TimeZoneId = timeZoneId;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string GenerateAvatarColor(string seed)
    {
        var palette = new[] { "#2563eb", "#7c3aed", "#059669", "#d97706", "#dc2626", "#0891b2" };
        var index = Math.Abs(seed.GetHashCode()) % palette.Length;
        return palette[index];
    }
}
