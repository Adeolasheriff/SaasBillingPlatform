using System.Security.Claims;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBilling_Platform.Middleware;

public class IdleSessionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdleSessionMiddleware> _logger;
    private readonly IConfiguration _configuration;

    private static readonly string[] ExcludedPaths =
    [
        "/api/v1/auth/login",
        "/api/v1/auth/register",
        "/api/v1/auth/refresh-token",
        "/api/v1/auth/verify-email",
        "/api/v1/auth/forgot-password",
        "/api/v1/auth/reset-password",
        "/api/v1/auth/resend-verification",
        "/health",
        "/swagger",
        "/hangfire"
    ];

    public IdleSessionMiddleware(
        RequestDelegate next,
        ILogger<IdleSessionMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context, ICacheService cacheService)
    {
        var path = context.Request.Path.Value?.ToLower() ?? string.Empty;

        // Skip unauthenticated requests and excluded paths
        if (!context.User.Identity?.IsAuthenticated == true ||
            ExcludedPaths.Any(p => path.StartsWith(p)))
        {
            await _next(context);
            return;
        }

        var userId = context.User
            .FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
        {
            await _next(context);
            return;
        }

        var sessionKey = $"session:active:{userId}";
        var idleTimeoutMinutes = int.Parse(
            _configuration["Session:IdleTimeoutMinutes"] ?? "5");

        var sessionExists = await cacheService.ExistsAsync(sessionKey);

        if (!sessionExists)
        {
            _logger.LogWarning(
                "Idle session expired for user {UserId}", userId);

            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Session expired due to inactivity. Please login again.",
                code = "SESSION_IDLE_TIMEOUT"
            });
            return;
        }

        // Session active — slide the expiry window forward
        // Every request resets the 5 minute clock
        await cacheService.SetAsync(
            sessionKey,
            true,
            TimeSpan.FromMinutes(idleTimeoutMinutes));

        await _next(context);
    }
}