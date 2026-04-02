using System.Net;
using System.Collections.Concurrent;

namespace APSRTC.Api.Middleware;

/// <summary>
/// Rate limiting middleware to prevent brute-force attacks on auth endpoints
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ConcurrentDictionary<string, (int count, DateTime resetTime)> _requestCounts;
    private readonly int _maxRequests;
    private readonly TimeSpan _windowDuration;

    public RateLimitingMiddleware(
        RequestDelegate next,
        int maxRequests = 5,
        int windowSeconds = 60)
    {
        _next = next;
        _maxRequests = maxRequests;
        _windowDuration = TimeSpan.FromSeconds(windowSeconds);
        _requestCounts = new ConcurrentDictionary<string, (int, DateTime)>();

        // Start cleanup task
        _ = Task.Run(CleanupExpiredEntriesAsync);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only rate limit auth endpoints
        var path = context.Request.Path.Value?.ToLower() ?? string.Empty;
        var isAuthEndpoint = path.Contains("/auth/login") ||
                           path.Contains("/auth/register") ||
                           path.Contains("/auth/forgot-password");

        if (!isAuthEndpoint)
        {
            await _next(context);
            return;
        }

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = $"{clientIp}:{path}";

        var now = DateTime.UtcNow;

        // Get or initialize the count
        var (count, resetTime) = _requestCounts.GetOrAdd(key, (0, now.Add(_windowDuration)));

        // Reset if window expired
        if (now > resetTime)
        {
            _requestCounts[key] = (1, now.Add(_windowDuration));
        }
        else if (count >= _maxRequests)
        {
            // Rate limit exceeded
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.ContentType = "application/json";

            var timeUntilReset = resetTime - now;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Too many requests. Please try again later.",
                retryAfterSeconds = (int)timeUntilReset.TotalSeconds
            });
            return;
        }
        else
        {
            // Increment count
            _requestCounts[key] = (count + 1, resetTime);
        }

        // Add rate limit info to response headers
        context.Response.Headers.Add("X-RateLimit-Limit", _maxRequests.ToString());
        context.Response.Headers.Add("X-RateLimit-Remaining", (Math.Max(0, _maxRequests - count - 1)).ToString());
        context.Response.Headers.Add("X-RateLimit-Reset", ((long)_requestCounts[key].resetTime.Subtract(DateTime.UnixEpoch).TotalSeconds).ToString());

        await _next(context);
    }

    private async Task CleanupExpiredEntriesAsync()
    {
        while (true)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5)); // Cleanup every 5 minutes
                var now = DateTime.UtcNow;

                foreach (var kvp in _requestCounts.ToList())
                {
                    if (now > kvp.Value.resetTime)
                    {
                        _requestCounts.TryRemove(kvp.Key, out _);
                    }
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}
