namespace SaasBillingPlatform.Application.Features.Payments.DTOs;

public class InitializePaymentResponse
{
    public string AuthorizationUrl { get; set; } = string.Empty; // Redirect user here
    public string Reference { get; set; } = string.Empty;        // Store this
    public string AccessCode { get; set; } = string.Empty;
}