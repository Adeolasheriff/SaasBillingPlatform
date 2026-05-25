using Hangfire;
using Hangfire.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Infrastructure.ExternalServices.Email;
using SaasBillingPlatform.Infrastructure.ExternalServices.Paystack;
using SaasBillingPlatform.Infrastructure.ExternalServices.Twillo;
using SaasBillingPlatform.Infrastructure.Features.Auth;
using SaasBillingPlatform.Infrastructure.Persistence;
using SaasBillingPlatform.Infrastructure.Redis;
using SaasBillingPlatform.Infrastructure.Repositories;
using StackExchange.Redis;

namespace SaasBillingPlatform.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        // EF Core
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // Redis
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration["Redis:ConnectionString"];
            options.InstanceName = "SaasBilling:";
        });

        services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(configuration["Redis:ConnectionString"]!));
        services.AddHangfire(config => config
       .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
       .UseSimpleAssemblyNameTypeSerializer()
       .UseRecommendedSerializerSettings()
       .UseSqlServerStorage(
        configuration.GetConnectionString("DefaultConnection"),
        new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.Zero,
            UseRecommendedIsolationLevel = true,
            DisableGlobalLocks = true
        })

      .UseFilter(new AutomaticRetryAttribute  // ← built-in, replaces custom filter
     {
        Attempts = 3,
        DelaysInSeconds = new[] { 60, 240, 540 } // 1 min, 4 min, 9 min
    }));


        // Paystack HTTP client
        services.AddHttpClient<IPaymentService, PaystackService>(client =>
        {
            client.BaseAddress = new Uri(configuration["Paystack:BaseUrl"]!);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Service registrations
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<DataSeeder>();

        // Email senders — order determines priority
        services.AddScoped<IEmailSender, SendGridEmailSender>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        // Core email infrastructure
        services.AddScoped<IProviderHealthTracker, ProviderHealthTracker>();
        services.AddScoped<SmartEmailDispatcher>();
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddScoped<OutboxProcessor>();
        services.AddScoped<OutboxCleanupJob>();
        services.AddScoped<TwilioService>();
        services.AddScoped<INotificationService, OutboxNotificationService>();
        services.AddScoped<UnverifiedUserCleanupJob>();

        return services;
    }
}