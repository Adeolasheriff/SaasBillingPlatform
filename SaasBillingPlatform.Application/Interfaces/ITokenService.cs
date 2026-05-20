using SaasBillingPlatform.Core.Features.Auth.Entities;

namespace SaasBillingPlatform.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(User user);
    string GenerateRefreshToken();
}