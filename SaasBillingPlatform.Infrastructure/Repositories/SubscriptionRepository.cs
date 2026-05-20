using Microsoft.EntityFrameworkCore;
using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;

namespace SaasBillingPlatform.Infrastructure.Repositories;
public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly AppDbContext _context;

    public SubscriptionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Plan?> GetPlanByIdAsync(Guid planId)
        => await _context.Plans.FindAsync(planId);

    public async Task<List<Plan>> GetAllActivePlansAsync()
        => await _context.Plans
            .Where(p => p.IsActive)
            .Include(p => p.PlanFeatures)
                .ThenInclude(pf => pf.Feature)
            .ToListAsync();

    public async Task<Subscription?> GetActiveSubscriptionAsync(Guid userId)
        => await _context.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.UserId == userId
                && s.Status == SubscriptionStatus.Active);

    public async Task<Subscription?> GetSubscriptionByIdAsync(Guid subscriptionId, Guid userId)
        => await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == subscriptionId && s.UserId == userId);

    public async Task AddSubscriptionAsync(Subscription subscription)
        => await _context.Subscriptions.AddAsync(subscription);

    public async Task<Subscription?> GetPendingSubscriptionAsync(Guid userId)
    => await _context.Subscriptions
        .FirstOrDefaultAsync(s => s.UserId == userId
            && s.Status == SubscriptionStatus.Pending);

    // using projection and asnotracking for reads to improve response time 
    public async Task<List<PlanResponse>> GetAllActivePlanProjectionsAsync()
    => await _context.Plans
        .Where(p => p.IsActive && !p.IsDeleted).AsNoTracking()
        .OrderBy(p => p.Name)
        .Select(p => new PlanResponse
        {
            Name = p.Name,
            Description = p.Description,
            Price = p.Price,
            BillingCycleInDays = p.BillingCycleInDays,
            Features = p.PlanFeatures
                .Where(pf => !pf.Feature.IsDeleted)
                .Select(pf => pf.Feature.Name)
                .ToList()
        })
        .ToListAsync();

    // using projection and asnotracking for reads to improve response time 
    public async Task<SubscriptionResponse?> GetActiveSubscriptionProjectionAsync(Guid userId)
    => await _context.Subscriptions
        .Where(s => s.UserId == userId
            && s.Status == SubscriptionStatus.Active
            && !s.IsDeleted).AsNoTracking()
        .Select(s => new SubscriptionResponse
        {
            Id = s.Id,
            PlanName = s.Plan.Name,
            Status = s.Status.ToString(),
            StartDate = s.StartDate,
            EndDate = s.EndDate
        })
        .FirstOrDefaultAsync();
    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();


}