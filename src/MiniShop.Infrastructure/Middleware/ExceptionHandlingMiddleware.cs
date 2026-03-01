using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniShop.Core.Exceptions;

namespace MiniShop.Infrastructure.Middleware;

/// <summary>
/// Centralized exception handling — converts domain exceptions to RFC 7807 ProblemDetails responses.
/// Reads correlation ID set by CorrelationIdMiddleware (must run after it in the pipeline).
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            logger.LogWarning("Validation failed: {Errors}", ex.Message);
            var correlationId = context.Items["CorrelationId"]?.ToString();
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/problem+json";

            var errors = ex.Errors
                .GroupBy(e => e.PropertyName.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc7807#section-3.1",
                title = "Validation Error",
                status = StatusCodes.Status400BadRequest,
                detail = "One or more validation errors occurred.",
                traceId = correlationId,
                errors
            });
        }
        catch (ForbiddenException ex)
        {
            logger.LogWarning("Forbidden access attempt: {Message}", ex.Message);
            var correlationId = context.Items["CorrelationId"]?.ToString();
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc7807",
                title = "Forbidden",
                status = StatusCodes.Status403Forbidden,
                detail = ex.Message,
                traceId = correlationId
            });
        }
        catch (NotFoundException ex)
        {
            logger.LogWarning("Resource not found: {Message}", ex.Message);
            var correlationId = context.Items["CorrelationId"]?.ToString();
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc7807",
                title = "Not Found",
                status = StatusCodes.Status404NotFound,
                detail = ex.Message,
                traceId = correlationId
            });
        }
        catch (ConflictException ex)
        {
            logger.LogWarning("Conflict: {Message}", ex.Message);
            var correlationId = context.Items["CorrelationId"]?.ToString();
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc7807",
                title = "Conflict",
                status = StatusCodes.Status409Conflict,
                detail = ex.Message,
                traceId = correlationId
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            var correlationId = context.Items["CorrelationId"]?.ToString();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc7807",
                title = "Internal Server Error",
                status = StatusCodes.Status500InternalServerError,
                detail = "An unexpected error occurred.",
                traceId = correlationId
            });
        }
    }
}
