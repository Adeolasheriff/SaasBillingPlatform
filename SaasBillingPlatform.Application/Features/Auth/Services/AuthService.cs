using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using System.Security.Cryptography;

namespace SaasBillingPlatform.Application.Features.Auth.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly ICacheService _cacheService;
    private readonly IAuditService _auditService;
    private readonly IOutboxService _outboxService;

    public AuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        ICacheService cacheService,
        IAuditService auditService,
        IOutboxService outboxService)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _cacheService = cacheService;
        _auditService = auditService;
        _outboxService = outboxService;
    }

    public async Task<Result<string>> RegisterAsync(RegisterRequest request)
    {
        if (await _userRepository.ExistsAsync(request.Email))
            return Result<string>.Failure("Email already registered", 409);

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        var passwordHash = await Task.Run(() => BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 10));
        var hashedToken = TokenHasher.Hash(rawToken);

        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email.ToLower().Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            PhoneNumber = request.PhoneNumber,
            Role = UserRole.User,
            EmailVerificationToken = hashedToken,
            EmailVerificationExpiry = DateTime.UtcNow.AddMinutes(10)
        };

        await _userRepository.AddAsync(user);

        _outboxService.StageEmail(new SendEmailRequest
        {
            To = user.Email,
            Subject = "Verify your email",
            Body = $@"<h2>Welcome {user.FirstName}!</h2>
                      <p>Expires in 10 mins.</p>
                      <a href='https://sassBillingPlatform.com/api/auth/verify-email?token={rawToken}'>
                          Verify Email
                      </a>"
        }, idempotencyKey: $"verify:{user.Id}:{Guid.NewGuid()}");

        // User + OutboxMessage saved atomically
        await _userRepository.SaveChangesAsync();

        await _auditService.LogAsync(user.Id, "Register", "User",
            null, new { user.Email, user.Role });

        return Result<string>.Success(
            "Registration successful. Please check your email to verify your account.", 201);
    }

    public async Task<Result<string>> VerifyEmailAsync(string token)
    {
        var hashedToken = TokenHasher.Hash(token);
        var user = await _userRepository.GetByVerificationTokenAsync(hashedToken);

        if (user is null)
            return Result<string>.Failure("Invalid verification token", 400);

        if (user.EmailVerificationExpiry < DateTime.UtcNow)
            return Result<string>.Failure("Token expired. Request a new one.", 400);

        if (user.IsEmailVerified)
            return Result<string>.Failure("Email already verified", 400);

        user.IsEmailVerified = true;
        user.EmailVerificationToken = null;
        user.EmailVerificationExpiry = null;
        await _userRepository.SaveChangesAsync();

        await _auditService.LogAsync(user.Id, "EmailVerified", "User");
        return Result<string>.Success("Email verified successfully. You can now log in.");
    }

    public async Task<Result<string>> ResendVerificationEmailAsync(string email)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLower().Trim());
        if (user is null)
            return Result<string>.Success("If this email exists you will receive a link.");

        if (user.IsEmailVerified)
            return Result<string>.Failure("Email already verified", 400);

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.EmailVerificationToken = TokenHasher.Hash(rawToken);
        user.EmailVerificationExpiry = DateTime.UtcNow.AddMinutes(10);

        _outboxService.StageEmail(new SendEmailRequest
        {
            To = user.Email,
            Subject = "Verify your email",
            Body = $@"<p>New verification link (expires in 10 mins):</p>
                      <a href='https://SaasBillingPlatform.com/api/auth/verify-email?token={rawToken}'>
                          Verify Email
                      </a>"
        }, idempotencyKey: $"resend:{user.Id}:{Guid.NewGuid()}");

        await _userRepository.SaveChangesAsync();
        return Result<string>.Success("Verification email sent if account exists.");
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLower().Trim());
        if (user is null)
            return Result<AuthResponse>.Failure("Invalid credentials", 401);

        var isValid = await Task.Run(() => BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash));
        if (!user.IsActive)
            return Result<AuthResponse>.Failure("Account is disabled", 403);

        if (!user.IsEmailVerified)
            return Result<AuthResponse>.Failure("Please verify your email before logging in", 403);

        var token = _tokenService.GenerateToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddHours(24);

        await _cacheService.SetAsync(
            $"session:active:{user.Id}", true, TimeSpan.FromMinutes(5));

        await _userRepository.SaveChangesAsync();
        await _auditService.LogAsync(user.Id, "Login", "User");

        return Result<AuthResponse>.Success(new AuthResponse
        {
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",
            Role = user.Role.ToString(),
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(24)
        });
    }

    public async Task<Result<string>> ForgotPasswordAsync(string email)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLower().Trim());

        if (user is null)
            return Result<string>.Success(
                "If this email is registered you will receive a reset link.");

        if (!user.IsEmailVerified)
            return Result<string>.Failure(
                "Please verify your email before resetting your password.", 403);

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.PasswordResetToken = TokenHasher.Hash(rawToken);
        user.PasswordResetExpiry = DateTime.UtcNow.AddMinutes(10);

        _outboxService.StageEmail(new SendEmailRequest
        {
            To = user.Email,
            Subject = "Reset your password",
            Body = $@"<h2>Password Reset Request</h2>
                      <p>Hi {user.FirstName},</p>
                      <p>Expires in 10 mins.</p>
                      <a href='https://saasbillingplatform.com/reset-password?token={rawToken}'
                         style='background:#4F46E5;color:white;padding:12px 24px;
                                text-decoration:none;border-radius:4px;display:inline-block'>
                          Reset Password
                      </a>
                      <p>If this wasn't you, ignore this email.</p>"
        }, idempotencyKey: $"reset:{user.Id}:{Guid.NewGuid()}");

        await _userRepository.SaveChangesAsync();
        await _auditService.LogAsync(user.Id, "ForgotPassword", "User");

        return Result<string>.Success(
            "If this email is registered you will receive a reset link.");
    }

    public async Task<Result<string>> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var hashedToken = TokenHasher.Hash(request.Token);
        var user = await _userRepository.GetByResetTokenAsync(hashedToken);

        if (user is null)
            return Result<string>.Failure("Invalid or expired reset token.", 400);

        if (user.PasswordResetExpiry < DateTime.UtcNow)
            return Result<string>.Failure("Reset token has expired.", 400);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetExpiry = null;
        user.SecurityStamp = Guid.NewGuid().ToString(); // invalidates all existing JWTs
        user.RefreshToken = null;                        //  clears refresh token
        user.RefreshTokenExpiry = null;

        _outboxService.StageEmail(new SendEmailRequest
        {
            To = user.Email,
            Subject = "Your password was changed",
            Body = $@"<h2>Password Changed</h2>
                      <p>Hi {user.FirstName},</p>
                      <p>Changed on {DateTime.UtcNow:dddd, MMMM d yyyy} 
                         at {DateTime.UtcNow:HH:mm} UTC.</p>
                      <p>If this wasn't you, contact support immediately.</p>"
        }, idempotencyKey: $"pwdchange:{user.Id}:{Guid.NewGuid()}");

        // Clear Redis session
        await _cacheService.RemoveAsync($"session:active:{user.Id}");
        await _userRepository.SaveChangesAsync();
        await _auditService.LogAsync(user.Id, "ResetPassword", "User");
        return Result<string>.Success("Password reset successful. You can now log in.");
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken)
    {
        var user = await _userRepository.GetByRefreshTokenAsync(refreshToken);
        if (user is null)
            return Result<AuthResponse>.Failure("Invalid refresh token", 401);

        if (user.RefreshTokenExpiry < DateTime.UtcNow)
            return Result<AuthResponse>.Failure("Refresh token expired. Please login again.", 401);

        if (!user.IsActive)
            return Result<AuthResponse>.Failure("Account is disabled", 403);

        var newRefreshToken = _tokenService.GenerateRefreshToken();
        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddHours(24);

        await _cacheService.SetAsync(
            $"session:active:{user.Id}", true, TimeSpan.FromMinutes(5));

        await _userRepository.SaveChangesAsync();

        var newToken = _tokenService.GenerateToken(user);
        await _auditService.LogAsync(user.Id, "RefreshToken", "User");

        return Result<AuthResponse>.Success(new AuthResponse
        {
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",
            Role = user.Role.ToString(),
            Token = newToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(24)
        });
    }

    public async Task<Result<string>> RevokeTokenAsync(string refreshToken)
    {
        var user = await _userRepository.GetByRefreshTokenAsync(refreshToken);
        if (user is null)
            return Result<string>.Failure("Invalid token", 400);

        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        await _userRepository.SaveChangesAsync();

        await _cacheService.RemoveAsync($"session:active:{user.Id}");
        await _auditService.LogAsync(user.Id, "Logout", "User");
        return Result<string>.Success("Logged out successfully.");
    }

    public async Task<Result<string>> GenerateOtpAsync(string phoneNumber)
    {
        var otp = GenerateSecureOtp();
        var cacheKey = $"otp:{phoneNumber}";
        await _cacheService.SetAsync(cacheKey, otp, TimeSpan.FromMinutes(5));

        // Single path — EnqueueSmsAsync handles save internally
        await _outboxService.EnqueueSmsAsync(new SendSmsRequest
        {
            To = phoneNumber,
            Message = $"Your SaaS Billing verification code is: {otp}. " +
                      "Expires in 5 minutes. Do not share it."
        }, idempotencyKey: $"otp:{phoneNumber}:{DateTime.UtcNow:yyyyMMddHHmm}");

        return Result<string>.Success("OTP sent successfully to your phone number.");
    }

    public async Task<Result<bool>> VerifyOtpAsync(string phoneNumber, string otp)
    {
        var cacheKey = $"otp:{phoneNumber}";
        var storedOtp = await _cacheService.GetAsync<string>(cacheKey);

        if (storedOtp is null)
            return Result<bool>.Failure("OTP expired or not found", 400);

        if (storedOtp != otp)
            return Result<bool>.Failure("Invalid OTP", 400);

        await _cacheService.RemoveAsync(cacheKey);
        return Result<bool>.Success(true);
    }

    private static string GenerateSecureOtp()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[4];
        rng.GetBytes(bytes);
        var value = BitConverter.ToUInt32(bytes, 0) % 1000000;
        return value.ToString("D6");
    }
}