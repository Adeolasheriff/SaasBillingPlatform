namespace SaasBillingPlatform.Application.Features.Subscriptions.DTOs;

public class PlanResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int BillingCycleInDays { get; set; }
    public List<string> Features { get; set; } = new();
}