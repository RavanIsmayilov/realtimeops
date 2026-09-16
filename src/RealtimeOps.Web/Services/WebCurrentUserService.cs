using System.Security.Claims;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Web.Services;

public class WebCurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; }
    public string? Email { get; }
    public string? RequestId { get; }
    public bool IsAuthenticated { get; }

    public WebCurrentUserService(IHttpContextAccessor accessor)
    {
        var user = accessor.HttpContext?.User;
        IsAuthenticated = user?.Identity?.IsAuthenticated ?? false;

        var idClaim = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        UserId = Guid.TryParse(idClaim, out var id) ? id : null;
        Email = user?.FindFirstValue(ClaimTypes.Email);
        RequestId = accessor.HttpContext?.TraceIdentifier;
    }
}
