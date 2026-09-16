using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Identity;

public interface IUserProfileService
{
    Task<Result<UserProfileDto>> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<Result<UserProfileDto>> UpdateAsync(Guid userId, UpdateUserProfileRequest request, CancellationToken cancellationToken);
    Task EnsureProfileExistsAsync(Guid userId, string email, string displayName, CancellationToken cancellationToken);
}
