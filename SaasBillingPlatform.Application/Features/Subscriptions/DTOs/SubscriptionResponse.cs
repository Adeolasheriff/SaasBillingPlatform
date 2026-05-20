namespace SaasBillingPlatform.Application.Features.Subscriptions.DTOs;

public class SubscriptionResponse
{
    public Guid Id { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    //Todo switch the hardcoded string to enum 
    public bool IsActive => Status == "Active" && EndDate > DateTime.UtcNow;
}