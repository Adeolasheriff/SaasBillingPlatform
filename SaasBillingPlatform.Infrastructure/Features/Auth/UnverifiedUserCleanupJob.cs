using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Infrastructure.Persistence;

namespace SaasBillingPlatform.Infrastructure.Features.Auth;

public class UnverifiedUserCleanupJob
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<UnverifiedUserCleanupJob> _logger;

    public UnverifiedUserCleanupJob(
        AppDbContext context,
        INotificationService notificationService,
        ILogger<UnverifiedUserCleanupJob> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        // Main orchestration method
        // Runs the cleanup lifecycle in order
        await SendReminderEmailsAsync();
        await SoftDeleteStaleUsersAsync();
        await HardDeleteOldUsersAsync();
    }

    private async Task SendReminderEmailsAsync()
    {
        // Send reminder after 24 hours
        // User still has another 24 hours before soft delete

        var reminderCutoffStart = DateTime.UtcNow.AddHours(-25);
        var reminderCutoffEnd = DateTime.UtcNow.AddHours(-24);

        var usersToRemind = await _context.Users
            .Where(u => !u.IsEmailVerified
                && !u.IsDeleted
                && u.CreatedAt >= reminderCutoffStart
                && u.CreatedAt < reminderCutoffEnd)
            .ToListAsync();

        foreach (var user in usersToRemind)
        {
            await _notificationService.QueueEmailAsync(new SendEmailRequest
            {
                To = user.Email,
                Subject = "Reminder — Verify your email address",
                Body = $@"
                    <h2>Hi {user.FirstName},</h2>

                    <p>Your account is still pending email verification.</p>

                    <p>
                        Your account will be deactivated in 
                        <strong>24 hours</strong> if verification is not completed.
                    </p>

                    <p>Click below to verify your email:</p>

                    <a href='https://yourapp.com/api/auth/verify-email?token={user.EmailVerificationToken}'
                       style='background:#4F46E5;
                              color:white;
                              padding:12px 24px;
                              text-decoration:none;
                              border-radius:4px;
                              display:inline-block'>
                        Verify Email
                    </a>

                    <p>
                        If you did not create this account,
                        you can safely ignore this email.
                    </p>"
            });
        }

        if (usersToRemind.Count != 0)
        {
            _logger.LogInformation(
                "Sent verification reminders to {Count} users",
                usersToRemind.Count);
        }
    }

    private async Task SoftDeleteStaleUsersAsync()
    {
        // After 48 hours without verification
        // Mark account as deleted instead of removing permanently

        var softDeleteCutoff = DateTime.UtcNow.AddHours(-48);

        var staleUsers = await _context.Users
            .Where(u => !u.IsEmailVerified
                && !u.IsDeleted
                && u.CreatedAt < softDeleteCutoff)
            .ToListAsync();

        foreach (var user in staleUsers)
        {
            user.IsDeleted = true;

            // Recommended improvement later:
            // user.DeletedAt = DateTime.UtcNow;
        }

        if (staleUsers.Count != 0)
        {
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Soft deleted {Count} unverified users",
                staleUsers.Count);
        }
    }

    private async Task HardDeleteOldUsersAsync()
    {
        // Permanently remove soft deleted users
        // after 10 days

        var hardDeleteCutoff = DateTime.UtcNow.AddDays(-10);

        var oldUsers = await _context.Users
            .IgnoreQueryFilters() // Includes soft deleted users
            .Where(u => u.IsDeleted
                && u.CreatedAt < hardDeleteCutoff)
            .ToListAsync();

        if (oldUsers.Count != 0)
        {
            _context.Users.RemoveRange(oldUsers);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Hard deleted {Count} old users",
                oldUsers.Count);
        }
    }
}