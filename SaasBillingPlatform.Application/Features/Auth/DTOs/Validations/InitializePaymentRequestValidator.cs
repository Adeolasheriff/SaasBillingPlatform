using FluentValidation;
using SaasBillingPlatform.Application.Features.Payments.DTOs;

namespace SaasBillingPlatform.Application.Features.Auth.DTOs.Validations;

public class InitializePaymentRequestValidator : AbstractValidator<InitializePaymentRequest>
{
    public InitializePaymentRequestValidator()
    {
        RuleFor(x => x.PlanId)
            .NotEmpty().WithMessage("Plan is required.");

        RuleFor(x => x.CallbackUrl)
            .NotEmpty().WithMessage("Callback URL is required.")
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("Callback URL must be a valid URL.");
    }
}