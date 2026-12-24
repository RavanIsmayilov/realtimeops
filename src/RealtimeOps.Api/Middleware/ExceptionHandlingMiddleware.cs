using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Exceptions;

namespace RealtimeOps.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var problemDetails = exception switch
        {
            ValidationException validationException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed.",
                Detail = string.Join(" ", validationException.Errors.Select(e => e.ErrorMessage)),
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1"
            },
            WorkspaceAccessDeniedException accessDenied => new ProblemDetails
            {
                Status = accessDenied.Error.Type == ErrorType.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status403Forbidden,
                Title = accessDenied.Error.Type == ErrorType.NotFound ? "Not found." : "Access denied.",
                Detail = accessDenied.Message,
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3"
            },
            DomainException domainException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Business rule violation.",
                Detail = domainException.Message,
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8"
            },
            DbUpdateConcurrencyException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict.",
                Detail = "This was modified by someone else. Reload and try again.",
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8"
            },
            UnauthorizedAccessException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized.",
                Type = "https://tools.ietf.org/html/rfc7235#section-3.1"
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1"
            }
        };

        if (problemDetails.Status == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception for request {RequestId}", context.TraceIdentifier);

        problemDetails.Instance = context.Request.Path;
        problemDetails.Extensions["requestId"] = context.TraceIdentifier;

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problemDetails);
    }
}
