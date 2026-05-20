using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasBillingPlatform.API.Common;
using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using System.Security.Claims;

namespace SaasBilling_Platform.Controller.Features.Subscriptions;

//[Route("api/subscriptions")]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/subscriptions")]
[Authorize]
public class SubscriptionsController : BaseController
{
    private readonly ISubscriptionService _subscriptionService;

    public SubscriptionsController(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPlans()
        => HandleResult(await _subscriptionService.GetAllPlansAsync());

    [HttpGet("active")]
    public async Task<IActionResult> GetActiveSubscription()
        => HandleResult(await _subscriptionService.GetActiveSubscriptionAsync(GetUserId()));

    [HttpPost("activate")]
    public async Task<IActionResult> Activate([FromBody] ActivateSubscriptionRequest request)
        => HandleResult(await _subscriptionService.InitializeSubscriptionAsync(GetUserId(), request.PlanId));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
        => HandleResult(await _subscriptionService.CancelAsync(id, GetUserId()));

    private Guid GetUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}