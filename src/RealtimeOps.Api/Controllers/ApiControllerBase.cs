using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : throw new UnauthorizedAccessException("No authenticated user.");
        }
    }

    protected ActionResult<T> FromResult<T>(Result<T> result)
    {
        if (result.IsSuccess) return Ok(result.Value);
        return ToProblem(result.Error!);
    }

    protected ActionResult FromResult(Result result)
    {
        if (result.IsSuccess) return NoContent();
        return ToProblem(result.Error!);
    }

    private ActionResult ToProblem(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(detail: error.Message, statusCode: statusCode, title: error.Type.ToString());
    }
}
