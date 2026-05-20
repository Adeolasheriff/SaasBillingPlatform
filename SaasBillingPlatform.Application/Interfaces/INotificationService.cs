using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;

public interface INotificationService
{
    Task<Result<bool>> SendEmailAsync(SendEmailRequest request);
    Task<Result<bool>> SendSmsAsync(SendSmsRequest request);
    Task QueueEmailAsync(SendEmailRequest request);     // Via Queue
    Task QueueSmsAsync(SendSmsRequest request);         // Via Queue
}