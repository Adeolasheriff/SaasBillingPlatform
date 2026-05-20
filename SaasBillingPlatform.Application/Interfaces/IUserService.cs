using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;

public interface IUserService
{
    Task<Result<UserResponse>> GetProfileAsync(Guid userId);
    Task<Result<UserResponse>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
    Task<Result<string>> DeleteAccountAsync(Guid userId);
    // Admin only
    Task<Result<PagedResult<UserResponse>>> GetAllUsersAsync(PagedRequest request);
    Task<Result<string>> DeactivateUserAsync(Guid userId);
}