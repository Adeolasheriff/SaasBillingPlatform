using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Payments.Entities;
using SaasBillingPlatform.Core.Features.Subscriptions.Entities;

namespace SaasBillingPlatform.Core.Features.Auth.Entities;

public class User : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
    public bool IsEmailVerified { get; set; } = false;
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetExpiry { get; set; }
    public string? EmailVerificationToken { get; set; }
    public DateTime? EmailVerificationExpiry { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    // Add to User.cs
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString();

    // Navigation
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}