namespace SaasBillingPlatform.Application.Features.Notifications.DTOs;

public class SendSmsRequest
{
    public string To { get; set; } = string.Empty;      // Phone number
    public string Message { get; set; } = string.Empty;
}