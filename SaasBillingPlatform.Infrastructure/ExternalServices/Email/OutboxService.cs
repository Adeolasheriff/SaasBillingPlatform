using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Notifications.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;
using System.Text.Json;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class OutboxService : IOutboxService
{
    private readonly AppDbContext _context;
    private readonly ILogger<OutboxService> _logger;

    public OutboxService(AppDbContext context, ILogger<OutboxService> logger)
    {
        _context = context;
        _logger = logger;
    }


    public void StageEmail(SendEmailRequest request, string? idempotencyKey = null)
    {
        var key = idempotencyKey
            ?? $"email:{request.To}:{request.Subject}:{DateTime.UtcNow:yyyyMMddHH}";

        // If duplicate, SaveChangesAsync throws DbUpdateException
        // which we catch at the caller level
        _context.OutboxMessages.Add(new OutboxMessage
        {
            Type = "Email",
            Payload = JsonSerializer.Serialize(request),
            IdempotencyKey = key,
            Status = OutboxStatus.Pending,
            MaxRetries = 3,
            NextRetryAt = DateTime.UtcNow
        });
    }

    public void StageSms(SendSmsRequest request, string? idempotencyKey = null)
    {
        var key = idempotencyKey
            ?? $"sms:{request.To}:{DateTime.UtcNow:yyyyMMddHHmm}";

        _context.OutboxMessages.Add(new OutboxMessage
        {
            Type = "SMS",
            Payload = JsonSerializer.Serialize(request),
            IdempotencyKey = key,
            Status = OutboxStatus.Pending,
            MaxRetries = 3,
            NextRetryAt = DateTime.UtcNow
        });
    }

    public async Task EnqueueEmailAsync(SendEmailRequest request, string? idempotencyKey = null)
    {
        var key = idempotencyKey
            ?? $"email:{request.To}:{request.Subject}:{DateTime.UtcNow:yyyyMMddHH}";

        _context.OutboxMessages.Add(new OutboxMessage
        {
            Type = "Email",
            Payload = JsonSerializer.Serialize(request),
            IdempotencyKey = key,
            Status = OutboxStatus.Pending,
            MaxRetries = 3,
            NextRetryAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException?.Message.Contains("unique",
                StringComparison.OrdinalIgnoreCase) == true)
        {
            // Duplicate key — silently skip, DB constraint did its job
            _logger.LogWarning("Duplicate outbox email skipped. Key: {Key}", key);
            _context.ChangeTracker.Clear(); // clear the failed entity from context
        }
    }

    public async Task EnqueueSmsAsync(SendSmsRequest request, string? idempotencyKey = null)
    {
        var key = idempotencyKey
            ?? $"sms:{request.To}:{DateTime.UtcNow:yyyyMMddHHmm}";

        _context.OutboxMessages.Add(new OutboxMessage
        {
            Type = "SMS",
            Payload = JsonSerializer.Serialize(request),
            IdempotencyKey = key,
            Status = OutboxStatus.Pending,
            MaxRetries = 3,
            NextRetryAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException?.Message.Contains("unique",
                StringComparison.OrdinalIgnoreCase) == true)
        {
            _logger.LogWarning("Duplicate outbox SMS skipped. Key: {Key}", key);
            _context.ChangeTracker.Clear();
        }
    }
}