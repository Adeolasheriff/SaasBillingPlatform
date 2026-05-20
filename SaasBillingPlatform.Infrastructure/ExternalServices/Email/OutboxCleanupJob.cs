using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Infrastructure.Persistence;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class OutboxCleanupJob
{
    private readonly AppDbContext _context;
    private readonly ILogger<OutboxCleanupJob> _logger;
    private readonly IConfiguration _configuration;

    private int RetentionDays =>
        int.Parse(_configuration["EmailProvider:OutboxRetentionDays"] ?? "7");

    public OutboxCleanupJob(
        AppDbContext context,
        ILogger<OutboxCleanupJob> logger,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task ExecuteAsync()
    {
        var cutoff = DateTime.UtcNow.AddDays(-RetentionDays);

        // Hard delete sent messages older than retention period
        var sentMessages = await _context.OutboxMessages
            .Where(o => o.Status == OutboxStatus.Sent
                && o.ProcessedAt < cutoff)
            .ToListAsync();

        if (sentMessages.Any())
        {
            _context.OutboxMessages.RemoveRange(sentMessages);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Cleaned up {Count} sent outbox messages older than {Days} days",
                sentMessages.Count, RetentionDays);
        }

        // Alert on permanently failed messages
        var failedCount = await _context.OutboxMessages
            .CountAsync(o => o.Status == OutboxStatus.Failed);

        if (failedCount > 0)
        {
            _logger.LogError(
                "{Count} outbox messages permanently failed and need attention",
                failedCount);
        }
    }
}