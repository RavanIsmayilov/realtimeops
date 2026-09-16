using RealtimeOps.Application.Common.Models;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Workspaces;

public interface IWorkspaceService
{
    Task<Result<WorkspaceDto>> CreateAsync(Guid ownerUserId, CreateWorkspaceRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<WorkspaceDto>>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<Result<WorkspaceDto>> GetByIdAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<WorkspaceMemberDto>>> GetMembersAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<WorkspaceInvitationDto>> InviteMemberAsync(Guid workspaceId, Guid actorUserId, InviteMemberRequest request, CancellationToken cancellationToken);
    Task<Result> AcceptInvitationAsync(string token, Guid userId, CancellationToken cancellationToken);
    Task<Result> ChangeMemberRoleAsync(Guid workspaceId, Guid actorUserId, Guid memberUserId, WorkspaceRole role, CancellationToken cancellationToken);
    Task<Result> RemoveMemberAsync(Guid workspaceId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken);
}
