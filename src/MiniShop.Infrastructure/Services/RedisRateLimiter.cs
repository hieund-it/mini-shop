using StackExchange.Redis;

namespace MiniShop.Infrastructure.Services;

/// <summary>
/// Lightweight Redis-backed counter used by middleware for distributed fixed-window rate limiting.
/// Uses a small Lua script to INCR + set EXPIRE atomically.
/// </summary>
public class RedisRateLimiter
{
    private readonly IConnectionMultiplexer _multiplexer;

    public RedisRateLimiter(IConnectionMultiplexer multiplexer)
    {
        _multiplexer = multiplexer;
    }

    /// <summary>
    /// Check whether an action identified by <paramref name="key"/> is allowed under a fixed-window rate limit.
    /// </summary>
    /// <param name="key">Redis key used to partition counts (e.g. "ratelimit:global:1.2.3.4").</param>
    /// <param name="limit">Maximum number of permits within the <paramref name="window"/>.</param>
    /// <param name="window">Time window for the fixed-window limiter.</param>
    /// <returns>True if the request is allowed; false when the limit is exceeded.</returns>
    public async Task<bool> IsAllowedAsync(string key, int limit, TimeSpan window)
    {
        var db = _multiplexer.GetDatabase();
        // Lua script performs INCR and sets EXPIRE on first increment so the operation is atomic.
        // Expiry is set in seconds (ARGV[1]) to match the provided TimeSpan window.
        const string lua = @"local c = redis.call('INCR', KEYS[1])
if tonumber(c) == 1 then
  redis.call('EXPIRE', KEYS[1], ARGV[1])
end
return c";

        var result = (long)await db.ScriptEvaluateAsync(lua, new RedisKey[] { key }, new RedisValue[] { (int)window.TotalSeconds });
        // If result <= limit the action is allowed.
        return result <= limit;
        // TODO: consider sliding-window or token-bucket approach for smoother rate limiting behavior.
    }
}