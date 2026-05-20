using SaasBillingPlatform.Application.Features.Notifications.DTOs;

namespace SaasBillingPlatform.Application.Interfaces;

public interface IOutboxService
{
    // Stages message in DbContext WITHOUT saving — for use within transactions
    void StageEmail(SendEmailRequest request, string? idempotencyKey = null);
    void StageSms(SendSmsRequest request, string? idempotencyKey = null);
    Task EnqueueEmailAsync(SendEmailRequest request, string? idempotencyKey = null);
    Task EnqueueSmsAsync(SendSmsRequest request, string? idempotencyKey = null);
}