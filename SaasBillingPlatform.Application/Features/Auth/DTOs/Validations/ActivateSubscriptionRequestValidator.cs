using FluentValidation;
using SaasBillingPlatform.Application.Features.Subscriptions.DTOs;

namespace SaasBillingPlatform.Application.Features.Auth.DTOs.Validations;

public class ActivateSubscriptionRequestValidator : AbstractValidator<ActivateSubscriptionRequest>
{
    public ActivateSubscriptionRequestValidator()
    {
        RuleFor(x => x.PlanId)
            .NotEmpty().WithMessage("Plan selection is required.");
    }
}