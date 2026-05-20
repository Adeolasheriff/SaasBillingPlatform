//using Microsoft.AspNetCore.Identity.Data;
using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;

public interface IAuthService
{
    Task<Result<string>> RegisterAsync(RegisterRequest request);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request);
    Task<Result<string>> GenerateOtpAsync(string phoneNumber);
    Task<Result<bool>> VerifyOtpAsync(string phoneNumber, string otp);
    Task<Result<string>> VerifyEmailAsync(string token);
    Task<Result<string>> ResendVerificationEmailAsync(string email);
    Task<Result<string>> ForgotPasswordAsync(string email);
    Task<Result<string>> ResetPasswordAsync(ResetPasswordRequest request);
    Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken);
    Task<Result<string>> RevokeTokenAsync(string refreshToken);
}