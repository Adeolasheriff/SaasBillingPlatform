using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Infrastructure.ExternalServices.Twillo;
using SaasBillingPlatform.Infrastructure.Persistence;
using System.Text.Json;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class OutboxProcessor
{
    private readonly AppDbContext _context;
    private readonly SmartEmailDispatcher _dispatcher;
    private readonly TwilioService _twilioService;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly IConfiguration _configuration;

    private int BatchSize =>
        int.Parse(_configuration["EmailProvider:OutboxBatchSize"] ?? "50");

    public OutboxProcessor(
        AppDbContext context,
        SmartEmailDispatcher dispatcher,
        TwilioService twilioService,
        ILogger<OutboxProcessor> logger,
        IConfiguration configuration)
    {
        _context = context;
        _dispatcher = dispatcher;
        _twilioService = twilioService;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task ProcessPendingAsync()
    {
        // Query pending messages ready for processing
        var messages = await _context.OutboxMessages
            .Where(o => o.Status == OutboxStatus.Pending
                && o.NextRetryAt <= DateTime.UtcNow
                && o.RetryCount < o.MaxRetries)
            .OrderBy(o => o.CreatedAt)
            .Take(BatchSize) // process in batches
            .ToListAsync();

        if (messages.Count == 0)
        {
            _logger.LogDebug("No pending outbox messages");
            return;
        }

        _logger.LogInformation(
            "Processing {Count} outbox messages", messages.Count);

        foreach (var message in messages)
        {
            // Mark as processing to prevent duplicate processing
            // if multiple Hangfire workers run simultaneously
            message.Status = OutboxStatus.Processing;
            await _context.SaveChangesAsync();

            try
            {
                if (message.Type == "Email")
                    await ProcessEmailAsync(message);
                else if (message.Type == "SMS")
                    await ProcessSmsAsync(message);
            }
            catch (Exception ex)
            {
                // Unexpected error — schedule retry
                _logger.LogError(ex,
                    "Unexpected error processing outbox message {Id}", message.Id);
                await ScheduleRetryAsync(message, ex.Message);
            }
        }
    }

    private async Task ProcessEmailAsync(
        Core.Features.Notifications.Entities.OutboxMessage message)
    {
        var request = JsonSerializer.Deserialize<SendEmailRequest>(message.Payload);
        if (request is null)
        {
            message.Status = OutboxStatus.Failed;
            message.ErrorMessage = "Invalid payload";
            await _context.SaveChangesAsync();
            return;
        }

        var (success, provider, error) = await _dispatcher.DispatchAsync(request);

        if (success)
        {
            message.Status = OutboxStatus.Sent;
            message.ProcessedAt = DateTime.UtcNow;
            message.ProcessedByProvider = provider;
            _logger.LogInformation(
                "Outbox message {Id} sent via {Provider}", message.Id, provider);
        }
        else
        {
            await ScheduleRetryAsync(message, error ?? "Unknown error");
        }

        await _context.SaveChangesAsync();
    }

    private async Task ProcessSmsAsync(
        Core.Features.Notifications.Entities.OutboxMessage message)
    {
        var request = JsonSerializer.Deserialize<SendSmsRequest>(message.Payload);
        if (request is null)
        {
            message.Status = OutboxStatus.Failed;
            message.ErrorMessage = "Invalid payload";
            await _context.SaveChangesAsync();
            return;
        }

        var result = await _twilioService.SendSmsAsync(request);

        if (result.IsSuccess)
        {
            message.Status = OutboxStatus.Sent;
            message.ProcessedAt = DateTime.UtcNow;
            message.ProcessedByProvider = "Twilio";
        }
        else
        {
            await ScheduleRetryAsync(message, result.Error ?? "Twilio failed");
        }

        await _context.SaveChangesAsync();
    }

    private async Task ScheduleRetryAsync(
        Core.Features.Notifications.Entities.OutboxMessage message, string error)
    {
        message.RetryCount++;
        message.ErrorMessage = error;

        if (message.RetryCount >= message.MaxRetries)
        {
            message.Status = OutboxStatus.Failed;
            _logger.LogError(
                "Outbox message {Id} permanently failed after {Retries} retries. Error: {Error}",
                message.Id, message.RetryCount, error);
        }
        else
        {
            // Exponential backoff: 2min, 4min, 8min
            var delayMinutes = Math.Pow(2, message.RetryCount);
            message.Status = OutboxStatus.Pending;
            message.NextRetryAt = DateTime.UtcNow.AddMinutes(delayMinutes);

            _logger.LogWarning(
                "Outbox message {Id} retry {Retry}/{Max} scheduled in {Delay} mins",
                message.Id, message.RetryCount, message.MaxRetries, delayMinutes);
        }

        await _context.SaveChangesAsync();
    }
}