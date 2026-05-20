namespace SaasBillingPlatform.Core.Features.Subscriptions.Entities;

// Join table - no BaseEntity needed, composite key
public class PlanFeature
{
    public Guid PlanId { get; set; }
    public Guid FeatureId { get; set; }

    // Navigation
    public Plan Plan { get; set; } = null!;
    public Feature Feature { get; set; } = null!;
}