using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Identity;

public class UpdateUserProfileRequestValidator : AbstractValidator<UpdateUserProfileRequest>
{
    public UpdateUserProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.TimeZoneId).NotEmpty().MaximumLength(80);
    }
}

public class UserProfileService : IUserProfileService
{
    private readonly IApplicationDbContext _db;

    public UserProfileService(IApplicationDbContext db) => _db = db;

    public async Task<Result<UserProfileDto>> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null ? Result.Failure<UserProfileDto>(Error.NotFound("User not found.")) : Result.Success(ToDto(user));
    }

    public async Task<Result<UserProfileDto>> UpdateAsync(Guid userId, UpdateUserProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return Result.Failure<UserProfileDto>(Error.NotFound("User not found."));

        user.UpdateProfile(request.DisplayName, request.TimeZoneId);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(user));
    }

    public async Task EnsureProfileExistsAsync(Guid userId, string email, string displayName, CancellationToken cancellationToken)
    {
        var exists = await _db.Users.AnyAsync(u => u.Id == userId, cancellationToken);
        if (exists) return;

        _db.Users.Add(new User(userId, email, displayName));
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static UserProfileDto ToDto(User u) => new(u.Id, u.Email, u.DisplayName, u.TimeZoneId, u.AvatarColor);
}
