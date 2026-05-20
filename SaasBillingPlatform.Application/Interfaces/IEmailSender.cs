using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;
public interface IEmailSender
{
    string Name { get; }
    int Priority { get; }       // Lower = tried first
    decimal CostPerEmail { get; }
    Task<Result<bool>> SendAsync(SendEmailRequest request);
}