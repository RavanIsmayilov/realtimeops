using System.Security.Claims;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Api.Authorization;

public class CurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; }
    public string? Email { get; }
    public string? RequestId { get; }
    public bool IsAuthenticated { get; }

    public CurrentUserService(IHttpContextAccessor accessor)
    {
        var user = accessor.HttpContext?.User;
        IsAuthenticated = user?.Identity?.IsAuthenticated ?? false;

        var idClaim = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub");
        UserId = Guid.TryParse(idClaim, out var id) ? id : null;
        Email = user?.FindFirstValue(ClaimTypes.Email);
        RequestId = accessor.HttpContext?.TraceIdentifier;
    }
}
