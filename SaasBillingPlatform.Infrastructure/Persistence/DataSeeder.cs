using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;

namespace SaasBillingPlatform.Infrastructure.Persistence;

public class DataSeeder
{
    private readonly AppDbContext _context;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(AppDbContext context, ILogger<DataSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            // Run pending migrations automatically on startup
            await _context.Database.MigrateAsync();

            await SeedFeaturesAsync();
            await SeedPlansAsync();
            await SeedAdminUserAsync();

            _logger.LogInformation("Database seeding completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database seeding failed");
            throw;
        }
    }

    private async Task SeedFeaturesAsync()
    {
        if (await _context.Features.AnyAsync()) return;

        var features = new List<Feature>
        {
            new() { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    Name = "Basic Dashboard", Description = "Access to basic dashboard" },
            new() { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                    Name = "API Access", Description = "Access to REST API" },
            new() { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                    Name = "Analytics", Description = "Advanced analytics and reports" },
            new() { Id = Guid.Parse("00000000-0000-0000-0000-000000000004"),
                    Name = "Priority Support", Description = "24/7 priority support" },
            new() { Id = Guid.Parse("00000000-0000-0000-0000-000000000005"),
                    Name = "Custom Integrations", Description = "Custom third-party integrations" },
        };

        await _context.Features.AddRangeAsync(features);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Features seeded");
    }

    private async Task SeedPlansAsync()
    {
        if (await _context.Plans.AnyAsync()) return;

        var basicPlanId = Guid.Parse("00000000-0000-0000-0001-000000000001");
        var premiumPlanId = Guid.Parse("00000000-0000-0000-0001-000000000002");

        var plans = new List<Plan>
        {
            new()
            {
                Id = basicPlanId,
                Name = "Basic",
                Description = "Perfect for individuals and small teams",
                Price = 5000,          // ₦5,000/month
                BillingCycleInDays = 30,
                IsActive = true
            },
            new()
            {
                Id = premiumPlanId,
                Name = "Premium",
                Description = "For growing businesses that need more power",
                Price = 15000,         // ₦15,000/month
                BillingCycleInDays = 30,
                IsActive = true
            }
        };

        await _context.Plans.AddRangeAsync(plans);
        await _context.SaveChangesAsync();

        // Wire features to plans
        var planFeatures = new List<PlanFeature>
        {
            // Basic gets features 1 and 2
            new() { PlanId = basicPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000001") },
            new() { PlanId = basicPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000002") },

            // Premium gets all features
            new() { PlanId = premiumPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000001") },
            new() { PlanId = premiumPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000002") },
            new() { PlanId = premiumPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000003") },
            new() { PlanId = premiumPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000004") },
            new() { PlanId = premiumPlanId,
                    FeatureId = Guid.Parse("00000000-0000-0000-0000-000000000005") },
        };

        await _context.PlanFeatures.AddRangeAsync(planFeatures);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Plans and features seeded");
    }

    private async Task SeedAdminUserAsync()
    {
        if (await _context.Users.AnyAsync(u => u.Role == UserRole.Admin)) return;

        var admin = new User
        {
            Id = Guid.Parse("00000000-0000-0000-0002-000000000001"),
            FirstName = "Super",
            LastName = "Admin",
            Email = "admin@platform.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234!"),
            Role = UserRole.Admin,
            IsActive = true,
            IsEmailVerified = true  // Admin is pre-verified
        };

        await _context.Users.AddAsync(admin);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Admin user seeded");
    }
}