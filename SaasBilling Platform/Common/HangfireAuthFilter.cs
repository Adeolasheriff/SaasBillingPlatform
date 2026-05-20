using Hangfire.Annotations;
using Hangfire.Dashboard;

namespace SaasBilling_Platform.Common;

public class HangfireAuthFilter : IDashboardAuthorizationFilter
{
    public bool Authorize([NotNull] DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        // In development — allow everyone
        if (httpContext.RequestServices
            .GetRequiredService<IWebHostEnvironment>().IsDevelopment())
            return true;

        // In production — must be authenticated Admin
        return httpContext.User.Identity?.IsAuthenticated == true
            && httpContext.User.IsInRole("Admin");
    }
}