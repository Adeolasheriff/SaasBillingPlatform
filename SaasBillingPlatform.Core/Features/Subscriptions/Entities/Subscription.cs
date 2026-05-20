using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using SaasBillingPlatform.Core.Features.Payments.Entities;

namespace SaasBillingPlatform.Core.Features.Subscriptions.Entities;

public class Subscription : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Pending;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // Navigation
    public User User { get; set; } = null!;
    public Plan Plan { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}