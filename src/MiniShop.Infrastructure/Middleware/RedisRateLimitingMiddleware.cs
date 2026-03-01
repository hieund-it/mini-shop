using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using MiniShop.Infrastructure.Services;

namespace MiniShop.Infrastructure.Middleware;

/// <summary>
/// Middleware that enforces distributed rate limits using Redis.
/// - Uses IP (or X-Forwarded-For) as the partition key by default.
/// - Provides login-specific and global fixed-window enforcement.
/// </summary>
public class RedisRateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly RedisRateLimiter _limiter;
    private readonly IConfiguration _config;

    public RedisRateLimitingMiddleware(RequestDelegate next, RedisRateLimiter limiter, IConfiguration config)
    {
        _next = next;
        _limiter = limiter;
        _config = config;
    }

    /// <summary>
    /// Apply rate limiting for login and global endpoints.
    /// Keys are partitioned by IP by default; consider using authenticated user id for per-user limits.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var generalLimit = _config.GetValue<int>("RateLimiting:GeneralPermitLimit", 100);
        var generalWindow = TimeSpan.FromSeconds(_config.GetValue<int>("RateLimiting:GeneralWindowSeconds", 60));
        var loginLimit = _config.GetValue<int>("RateLimiting:LoginPermitLimit", 6);
        var loginWindow = TimeSpan.FromSeconds(_config.GetValue<int>("RateLimiting:LoginWindowSeconds", 60));

        // Prefer remote IP provided by the server; if behind a proxy use X-Forwarded-For header (first value).
        // TODO: in authenticated scenarios use user id/API key for partitioning instead of IP.
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "unknown";
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            var key = $"ratelimit:login:{ip}";
            var allowed = await _limiter.IsAllowedAsync(key, loginLimit, loginWindow);
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
        }
        else
        {
            var key = $"ratelimit:global:{ip}";
            var allowed = await _limiter.IsAllowedAsync(key, generalLimit, generalWindow);
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
        }

        await _next(context);
    }
}