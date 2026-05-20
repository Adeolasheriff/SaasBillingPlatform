using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Core.Features.Subscriptions.Entities;

public class Feature : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Navigation
    public ICollection<PlanFeature> PlanFeatures { get; set; } = new List<PlanFeature>();
}