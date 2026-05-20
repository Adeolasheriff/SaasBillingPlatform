using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

// Thin wrapper — all roads lead to the outbox
public class OutboxNotificationService : INotificationService
{
    private readonly IOutboxService _outboxService;

    public OutboxNotificationService(IOutboxService outboxService)
    {
        _outboxService = outboxService;
    }

    public async Task<Result<bool>> SendEmailAsync(SendEmailRequest request)
    {
        await _outboxService.EnqueueEmailAsync(request);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> SendSmsAsync(SendSmsRequest request)
    {
        await _outboxService.EnqueueSmsAsync(request);
        return Result<bool>.Success(true);
    }

    public async Task QueueEmailAsync(SendEmailRequest request)
        => await _outboxService.EnqueueEmailAsync(request);

    public async Task QueueSmsAsync(SendSmsRequest request)
        => await _outboxService.EnqueueSmsAsync(request);
}