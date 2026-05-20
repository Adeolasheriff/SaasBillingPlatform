using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;

public interface ISubscriptionService
{
    Task<Result<SubscriptionResponse>> InitializeSubscriptionAsync(Guid userId, Guid planId);
    Task<Result<SubscriptionResponse>> GetActiveSubscriptionAsync(Guid userId);
    Task<Result<bool>> CancelAsync(Guid subscriptionId, Guid userId);
    Task<Result<List<PlanResponse>>> GetAllPlansAsync();
}