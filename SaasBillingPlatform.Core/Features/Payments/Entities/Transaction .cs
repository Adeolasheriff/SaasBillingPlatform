using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Core.Features.Payments.Entities;

public class Transaction : BaseEntity
{
    public Guid PaymentId { get; set; }
    public string Gateway { get; set; } = "Paystack";
    public string RawResponse { get; set; } = string.Empty; // JSON stored as string

    // Navigation
    public Payment Payment { get; set; } = null!;
}