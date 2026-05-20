using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Core.Features.Auth.Entities;

namespace SaasBillingPlatform.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(string email);
    Task AddAsync(User user); 
    Task<User?> GetByVerificationTokenAsync(string token);
    Task<User?> GetByResetTokenAsync(string token);
    Task<List<User>> GetAllAsync();
    Task<User?> GetByRefreshTokenAsync(string refreshToken);
    Task<(List<User> Users, int TotalCount)> GetAllPagedAsync(int page, int pageSize);
    Task<UserResponse?> GetProfileProjectionAsync(Guid userId);
    //Task InvalidateUserCacheVersionAsync(); // signals cache is stale
    Task SaveChangesAsync();
}