namespace RealtimeOps.Application.Identity;

public sealed record UserProfileDto(Guid Id, string Email, string DisplayName, string TimeZoneId, string? AvatarColor);

public sealed record UpdateUserProfileRequest(string DisplayName, string TimeZoneId);
