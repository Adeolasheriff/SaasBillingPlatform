namespace SaasBillingPlatform.Application.Features.Auth.DTOs;

public class RevokeTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}