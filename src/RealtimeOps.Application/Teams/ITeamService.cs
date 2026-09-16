using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Teams;

public interface ITeamService
{
    Task<Result<IReadOnlyList<TeamDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<TeamDto>> GetByIdAsync(Guid workspaceId, Guid teamId, Guid userId, CancellationToken cancellationToken);
    Task<Result<TeamDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateTeamRequest request, CancellationToken cancellationToken);
    Task<Result<TeamDto>> UpdateAsync(Guid workspaceId, Guid teamId, Guid actorUserId, UpdateTeamRequest request, CancellationToken cancellationToken);
    Task<Result> AddMemberAsync(Guid workspaceId, Guid teamId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken);
    Task<Result> RemoveMemberAsync(Guid workspaceId, Guid teamId, Guid actorUserId, Guid memberUserId, CancellationToken cancellationToken);
}
