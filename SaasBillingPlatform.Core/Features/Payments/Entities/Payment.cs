using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;

namespace SaasBillingPlatform.Core.Features.Payments.Entities;

public class Payment : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid SubscriptionId { get; set; }
    public string Reference { get; set; } = string.Empty; // Paystack reference
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    // Navigation
    public User User { get; set; } = null!;
    public Subscription Subscription { get; set; } = null!;
    public Transaction? Transaction { get; set; }
}