namespace SaasBillingPlatform.Application.Features.Auth.DTOs;

public class GenerateOtpRequest
{
    public string PhoneNumber { get; set; } = string.Empty;
}