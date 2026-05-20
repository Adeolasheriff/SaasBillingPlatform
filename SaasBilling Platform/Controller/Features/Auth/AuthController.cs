using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasBillingPlatform.API.Common;
using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBilling_Platform.Controller.Features.Auth;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
      => HandleResult(await _authService.RegisterAsync(request));

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
        => HandleResult(await _authService.LoginAsync(request));

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        => HandleResult(await _authService.ForgotPasswordAsync(request.Email));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        => HandleResult(await _authService.ResetPasswordAsync(request));

    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token)
        => HandleResult(await _authService.VerifyEmailAsync(token));

    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest request)
        => HandleResult(await _authService.ResendVerificationEmailAsync(request.Email));

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    => HandleResult(await _authService.RefreshTokenAsync(request.RefreshToken));

    [HttpPost("revoke-token")]
    [Authorize]
    public async Task<IActionResult> RevokeToken([FromBody] RevokeTokenRequest request)
        => HandleResult(await _authService.RevokeTokenAsync(request.RefreshToken));

    [HttpPost("otp/generate")]
    [Authorize]
    public async Task<IActionResult> GenerateOtp([FromBody] GenerateOtpRequest request)
        => HandleResult(await _authService.GenerateOtpAsync(request.PhoneNumber));

    [HttpPost("otp/verify")]
    [Authorize]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        => HandleResult(await _authService.VerifyOtpAsync(request.PhoneNumber, request.Otp));
}
