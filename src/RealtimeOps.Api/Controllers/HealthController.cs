using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db) => _db = db;

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "healthy", timeUtc = DateTimeOffset.UtcNow });

    [HttpGet("ready")]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
        return canConnect ? Ok(new { status = "ready" }) : StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "not-ready" });
    }
}
