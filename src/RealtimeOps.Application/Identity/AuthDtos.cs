namespace RealtimeOps.Application.Identity;

public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record ConfirmEmailRequest(string UserId, string Token);
public sealed record AuthResultDto(string AccessToken, DateTimeOffset ExpiresAtUtc, UserProfileDto User);
