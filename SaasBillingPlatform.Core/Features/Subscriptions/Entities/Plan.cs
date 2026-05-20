using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Core.Features.Subscriptions.Entities;

public class Plan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int BillingCycleInDays { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<PlanFeature> PlanFeatures { get; set; } = new List<PlanFeature>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}