using FluentValidation;

namespace SaasBillingPlatform.Application.Features.Auth.DTOs.Validations;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
            .MaximumLength(50).WithMessage("First name must not exceed 50 characters.")
            .Matches(@"^[a-zA-Z\s-]+$").WithMessage("First name can only contain letters.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
            .MaximumLength(50).WithMessage("Last name must not exceed 50 characters.")
            .Matches(@"^[a-zA-Z\s-]+$").WithMessage("Last name can only contain letters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(256).WithMessage("Email must not exceed 256 characters.")
            .EmailAddress().WithMessage("Invalid email format.")
            .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")
            .WithMessage("Email format is not valid.");

        //RuleFor(x => x.Password)
        //    .NotEmpty().WithMessage("Password is required.")
        //    .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
        //    .MaximumLength(100).WithMessage("Password must not exceed 100 characters.")
        //    .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
        //    .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
        //    .Matches(@"[0-9]").WithMessage("Password must contain at least one number.")
        //    .Matches(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?]")
        //    .WithMessage("Password must contain at least one special character.");

        //RuleFor(x => x.PhoneNumber)
        //    .Matches(@"^\+?[1-9]\d{7,14}$")
        //    .WithMessage("Phone number must be between 8 and 15 digits and can start with +.")
        //    .When(x => !string.IsNullOrEmpty(x.PhoneNumber)); // Only validate if provided
    }
}