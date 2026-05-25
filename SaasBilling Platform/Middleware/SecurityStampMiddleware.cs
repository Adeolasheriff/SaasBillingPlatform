using System.Security.Claims;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBilling_Platform.Middleware;

public class SecurityStampMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityStampMiddleware> _logger;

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

    public SecurityStampMiddleware(
        RequestDelegate next,
        ILogger<SecurityStampMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ICacheService cacheService,
        IUserRepository userRepository)
    {
        var path = context.Request.Path.Value?.ToLower() ?? string.Empty;

        // Skip unauthenticated requests and excluded paths
        if (!context.User.Identity?.IsAuthenticated == true ||
            ExcludedPaths.Any(p => path.StartsWith(p)))
        {
            await _next(context);
            return;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var stampInToken = context.User.FindFirstValue("stamp");

        // No stamp in token — old token issued before SecurityStamp
        // was added. Force re-login.
        if (userId is null || stampInToken is null)
        {
            await RespondUnauthorized(context, "Token is missing security stamp. Please login again.");
            return;
        }

        var cacheKey = $"stamp:{userId}";

        // Redis first — avoids DB hit on every request
        var cachedStamp = await cacheService.GetAsync<string>(cacheKey);

        if (cachedStamp is null)
        {
            // Cache miss — hit DB once, cache for 10 minutes
            var user = await userRepository.GetByIdAsync(Guid.Parse(userId));

            if (user is null)
            {
                await RespondUnauthorized(context, "User not found.");
                return;
            }

            cachedStamp = user.SecurityStamp;

            await cacheService.SetAsync(
                cacheKey,
                cachedStamp,
                TimeSpan.FromMinutes(10));
        }

        // Stamp mismatch — password changed, all sessions invalidated
        if (cachedStamp != stampInToken)
        {
            _logger.LogWarning(
                "Security stamp mismatch for user {UserId}. Session invalidated.", userId);

            await RespondUnauthorized(context,
                "Session has been invalidated. Please login again.");
            return;
        }

        await _next(context);
    }

    private static async Task RespondUnauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            error = message,
            code = "SECURITY_STAMP_INVALID"
        });
    }
}