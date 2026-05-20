using System.Security.Claims;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBilling_Platform.Middleware;

public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitMiddleware> _logger;

    // Default limits
    private const int DefaultMaxRequests = 60;
    private const int WindowSeconds = 60;

    public RateLimitMiddleware(RequestDelegate next, ILogger<RateLimitMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ICacheService cacheService)
    {
        //  Identify user (UserId OR IP)
        var identifier = GetIdentifier(context);

        //  Identify endpoint (for per-endpoint limiting)
        var endpoint = context.Request.Path.ToString().ToLower();

        //  Build unique cache key
        var cacheKey = $"ratelimit:{identifier}:{endpoint}";

        //  Get current count
        var currentCount = await cacheService.GetAsync<int?>(cacheKey) ?? 0;

        //  Determine limit (can customize per endpoint)
        var maxRequests = GetLimitForEndpoint(endpoint);

        //  Check limit
        if (currentCount >= maxRequests)
        {
            _logger.LogWarning("Rate limit exceeded for {Identifier} on {Endpoint}", identifier, endpoint);

            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = WindowSeconds.ToString();

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Too many requests. Please slow down.",
                retryAfterSeconds = WindowSeconds
            });

            return;
        }

        // Increment counter (set expiry only on first request)
        await cacheService.SetAsync(
            cacheKey,
            currentCount + 1,
            currentCount == 0 ? TimeSpan.FromSeconds(WindowSeconds) : null
        );

        await _next(context);
    }

    // Identify user or fallback to IP
    private static string GetIdentifier(HttpContext context)
    {
        // If logged in  use userId
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
            return $"user:{userId}";

        // If not  use IP (proxy-safe)
        var ip = context.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                 ?? context.Connection.RemoteIpAddress?.ToString()
                 ?? "anonymous";

        return $"ip:{ip}";
    }

    // Customize limits per endpoint
    private static int GetLimitForEndpoint(string endpoint)
    {
        if (endpoint.Contains("/api/auth/login"))
            return 3; // strict login protection

        if (endpoint.Contains("/api/auth/register"))
            return 5;// prevent spam accounts

        if (endpoint.Contains("/api/payments"))
            return 10; // sensitive endpoint

        return DefaultMaxRequests; // default for others
    }
}