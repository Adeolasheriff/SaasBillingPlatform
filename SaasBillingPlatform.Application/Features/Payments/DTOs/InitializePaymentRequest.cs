namespace SaasBillingPlatform.Application.Features.Payments.DTOs;

public class InitializePaymentRequest
{
    public Guid PlanId { get; set; }
    public string CallbackUrl { get; set; } = string.Empty;
}