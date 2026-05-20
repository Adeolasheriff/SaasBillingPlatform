using Microsoft.EntityFrameworkCore;
using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;

namespace SaasBillingPlatform.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim());

    public async Task<User?> GetByIdAsync(Guid id)
        => await _context.Users.FindAsync(id);

    public async Task<bool> ExistsAsync(string email)
        => await _context.Users
            .AnyAsync(u => u.Email == email.ToLower().Trim());

    public async Task AddAsync(User user)
        => await _context.Users.AddAsync(user);

    public async Task<User?> GetByVerificationTokenAsync(string token)
    => await _context.Users
        .FirstOrDefaultAsync(u => u.EmailVerificationToken == token);

    public async Task<User?> GetByResetTokenAsync(string token)
    => await _context.Users
        .FirstOrDefaultAsync(u => u.PasswordResetToken == token);

    public async Task<User?> GetByRefreshTokenAsync(string refreshToken)
    => await _context.Users
        .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken);

    public async Task<(List<User> Users, int TotalCount)> GetAllPagedAsync(
    int page, int pageSize)
    {
        // Projection at DB level — only fetch what we need
        var query = _context.Users
            .Where(u => !u.IsDeleted)
            .OrderBy(u => u.CreatedAt);

        var totalCount = await query.CountAsync();

        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (users, totalCount);
    }

    public async Task<UserResponse?> GetProfileProjectionAsync(Guid userId)
    => await _context.Users
        .Where(u => u.Id == userId && !u.IsDeleted).AsNoTracking()
        .Select(u => new UserResponse
        {
            FullName = u.FirstName + " " + u.LastName,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            Role = u.Role.ToString(),
            IsEmailVerified = u.IsEmailVerified,
            CreatedAt = u.CreatedAt
        })
        .FirstOrDefaultAsync();
    public async Task SaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException?.Message.Contains("unique",
                StringComparison.OrdinalIgnoreCase) == true)
        {
            // Let it bubble — caller decides how to handle
            throw;
        }
    }

    public async Task<List<User>> GetAllAsync()
    => await _context.Users.ToListAsync();
}