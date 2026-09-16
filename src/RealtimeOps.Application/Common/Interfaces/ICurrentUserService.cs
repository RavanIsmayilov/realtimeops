namespace RealtimeOps.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    string? RequestId { get; }
    bool IsAuthenticated { get; }
}
