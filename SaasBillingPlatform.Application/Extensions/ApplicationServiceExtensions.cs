using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SaasBillingPlatform.Application.Features.Auth.Services;
using SaasBillingPlatform.Application.Features.Subscriptions.Services;
using SaasBillingPlatform.Application.Features.Users.Services;
using SaasBillingPlatform.Application.Interfaces;
using System.Reflection;

namespace SaasBillingPlatform.Application.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();

        return services;
    }
}