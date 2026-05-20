using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;

namespace SaasBillingPlatform.Application.Features.Subscriptions.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ICacheService _cacheService;
    private readonly IAuditService _auditService;

    public SubscriptionService(
        ISubscriptionRepository subscriptionRepository,
        ICacheService cacheService,
        IAuditService auditService)
    {
        _subscriptionRepository = subscriptionRepository;
        _cacheService = cacheService;
        _auditService = auditService;
    }

    public async Task<Result<List<PlanResponse>>> GetAllPlansAsync()
    {
        // Todo store cache value in a separate file
        const string cacheKey = "plans:all";
        var cached = await _cacheService.GetAsync<List<PlanResponse>>(cacheKey);
        if (cached is not null)
            return Result<List<PlanResponse>>.Success(cached);

        var plans = await _subscriptionRepository.GetAllActivePlanProjectionsAsync();
        await _cacheService.SetAsync(cacheKey, plans, TimeSpan.FromMinutes(10));
        return Result<List<PlanResponse>>.Success(plans);
    }

    public async Task<Result<SubscriptionResponse>> InitializeSubscriptionAsync(Guid userId, Guid planId)
    {
        var plan = await _subscriptionRepository.GetPlanByIdAsync(planId);
        if (plan is null || !plan.IsActive)
            return Result<SubscriptionResponse>.Failure("Plan not found", 404);

        var existing = await _subscriptionRepository.GetActiveSubscriptionAsync(userId);
        if (existing is not null)
            return Result<SubscriptionResponse>.Failure("User already has an active subscription", 409);

        // Check for existing pending — don't create duplicates
        var pendingExists = await _subscriptionRepository.GetPendingSubscriptionAsync(userId);
        if (pendingExists is not null)
            return Result<SubscriptionResponse>.Failure(
                "Complete your pending payment first", 409);

        var subscription = new Subscription
        {
            UserId = userId,
            PlanId = planId,
            Status = SubscriptionStatus.Pending,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(plan.BillingCycleInDays)
        };

        await _subscriptionRepository.AddSubscriptionAsync(subscription);
        await _subscriptionRepository.SaveChangesAsync();

        await _auditService.LogAsync(userId, "ActivateSubscription", "Subscription",
            null, new { planId, subscription.Status });

        return Result<SubscriptionResponse>.Success(new SubscriptionResponse
        {
            Id = subscription.Id,
            PlanName = plan.Name,
            Status = subscription.Status.ToString(),
            StartDate = subscription.StartDate,
            EndDate = subscription.EndDate
        }, 201);
    }

    public async Task<Result<SubscriptionResponse>> GetActiveSubscriptionAsync(Guid userId)
    {
        var subscription = await _subscriptionRepository
            .GetActiveSubscriptionProjectionAsync(userId);

        if (subscription is null)
            return Result<SubscriptionResponse>.Failure("No active subscription found", 404);

        return Result<SubscriptionResponse>.Success(subscription);
    }

    public async Task<Result<bool>> CancelAsync(Guid subscriptionId, Guid userId)
    {
        var subscription = await _subscriptionRepository
            .GetSubscriptionByIdAsync(subscriptionId, userId);

        if (subscription is null)
            return Result<bool>.Failure("Subscription not found", 404);

        if (subscription.Status == SubscriptionStatus.Cancelled)
            return Result<bool>.Failure("Subscription already cancelled", 400);

        var oldStatus = subscription.Status;
        subscription.Status = SubscriptionStatus.Cancelled;
        await _subscriptionRepository.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CancelSubscription", "Subscription",
            new { Status = oldStatus }, new { Status = SubscriptionStatus.Cancelled });

        return Result<bool>.Success(true);
    }

}