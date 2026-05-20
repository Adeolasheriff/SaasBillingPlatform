using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;

namespace SaasBillingPlatform.Application.Interfaces;

public interface ISubscriptionRepository
{
    Task<Plan?> GetPlanByIdAsync(Guid planId);
    Task<List<Plan>> GetAllActivePlansAsync();
    Task<Subscription?> GetActiveSubscriptionAsync(Guid userId);
    Task<Subscription?> GetSubscriptionByIdAsync(Guid subscriptionId, Guid userId);
    Task AddSubscriptionAsync(Subscription subscription);
    Task<Subscription?> GetPendingSubscriptionAsync(Guid userId);
    Task<List<PlanResponse>> GetAllActivePlanProjectionsAsync();
    Task<SubscriptionResponse?> GetActiveSubscriptionProjectionAsync(Guid userId);
    Task SaveChangesAsync();
}