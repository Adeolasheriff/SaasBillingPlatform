using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Features.Users.Services;
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAuditService _auditService;
        private readonly ICacheService _cacheService;

        private const string CacheVersionKey = "users:cache:version";

        public UserService(
            IUserRepository userRepository,
            IAuditService auditService,
            ICacheService cacheService)
        {
            _userRepository = userRepository;
            _auditService = auditService;
            _cacheService = cacheService;
        }

        public async Task<Result<PagedResult<UserResponse>>> GetAllUsersAsync(
            PagedRequest request)
        {
            // Get current cache version
            var version = await GetCacheVersionAsync();
            var cacheKey = $"users:all:page:{request.Page}:size:{request.PageSize}:v:{version}";

            // Check cache first
            var cached = await _cacheService.GetAsync<PagedResult<UserResponse>>(cacheKey);
            if (cached is not null)
                return Result<PagedResult<UserResponse>>.Success(cached);

            // Cache miss — hit DB with projection
            var (users, totalCount) = await _userRepository
                .GetAllPagedAsync(request.Page, request.PageSize);

            var result = new PagedResult<UserResponse>
            {
                Items = users.Select(u => new UserResponse
                {
                    Id = u.Id,
                    FullName = $"{u.FirstName} {u.LastName}",
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Role = u.Role.ToString(),
                    IsEmailVerified = u.IsEmailVerified,
                    CreatedAt = u.CreatedAt
                }).ToList(),
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize
            };

            // Cache with no expiry — only invalidated by version bump
            // TTL still set as safety net (1 hour)
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromHours(1));

            return Result<PagedResult<UserResponse>>.Success(result);
        }

        public async Task<Result<UserResponse>> GetProfileAsync(Guid userId)
        {
            // Projection — only fetch what we return
            var response = await _userRepository.GetProfileProjectionAsync(userId);

            if (response is null)
                return Result<UserResponse>.Failure("User not found", 404);

            return Result<UserResponse>.Success(response);
        }

        public async Task<Result<UserResponse>> UpdateProfileAsync(
            Guid userId, UpdateProfileRequest request)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
                return Result<UserResponse>.Failure("User not found", 404);

            var oldValues = new { user.FirstName, user.LastName, user.PhoneNumber };

            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.PhoneNumber = request.PhoneNumber;

            await _userRepository.SaveChangesAsync();

            // Invalidate cache — data changed
            await BumpCacheVersionAsync();

            await _auditService.LogAsync(userId, "UpdateProfile", "User",
                oldValues, new { request.FirstName, request.LastName, request.PhoneNumber });

            return Result<UserResponse>.Success(new UserResponse
            {
                Id = user.Id,
                FullName = $"{user.FirstName} {user.LastName}",
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                IsEmailVerified = user.IsEmailVerified,
                CreatedAt = user.CreatedAt
            });
        }

        public async Task<Result<string>> DeleteAccountAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
                return Result<string>.Failure("User not found", 404);

            user.IsDeleted = true;
            await _userRepository.SaveChangesAsync();

            // User removed from list — invalidate cache
            await BumpCacheVersionAsync();

            await _auditService.LogAsync(userId, "DeleteAccount", "User",
                new { user.IsDeleted }, new { IsDeleted = true });

            return Result<string>.Success("Account deleted successfully.");
        }

        public async Task<Result<string>> DeactivateUserAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
                return Result<string>.Failure("User not found", 404);

            if (!user.IsActive)
                return Result<string>.Failure("User already deactivated", 400);

            user.IsActive = false;
            await _userRepository.SaveChangesAsync();

            // User status changed — invalidate cache
            await BumpCacheVersionAsync();

            await _auditService.LogAsync(userId, "DeactivateUser", "User",
                new { user.IsActive }, new { IsActive = false });

            return Result<string>.Success("User deactivated successfully.");
        }

        private async Task<int> GetCacheVersionAsync()
        {
            var version = await _cacheService.GetAsync<int?>(CacheVersionKey);
            if (version is null)
            {
                // First run — initialise version
                await _cacheService.SetAsync(CacheVersionKey, 1, TimeSpan.FromDays(365));
                return 1;
            }
            return version.Value;
        }

        private async Task BumpCacheVersionAsync()
        {
            var current = await GetCacheVersionAsync();
            await _cacheService.SetAsync(
                CacheVersionKey,
                current + 1,
                TimeSpan.FromDays(365));
            // Old cache keys now orphaned — they'll expire naturally via their 1hr TTL
            // New requests use new version → cache miss → fresh data from DB
        }
    }
