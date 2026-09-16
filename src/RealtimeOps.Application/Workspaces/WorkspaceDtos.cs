using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Workspaces;

public sealed record WorkspaceDto(Guid Id, string Name, string Slug, Guid OwnerUserId, DateTimeOffset CreatedAtUtc);

public sealed record WorkspaceMemberDto(Guid Id, Guid UserId, string DisplayName, string Email, WorkspaceRole Role, bool IsActive, DateTimeOffset CreatedAtUtc);

public sealed record CreateWorkspaceRequest(string Name, string Slug);

public sealed record InviteMemberRequest(string Email, WorkspaceRole Role);

public sealed record WorkspaceInvitationDto(Guid Id, string Email, WorkspaceRole Role, string Status, DateTimeOffset ExpiresAtUtc);

public sealed record ChangeMemberRoleRequest(WorkspaceRole Role);
