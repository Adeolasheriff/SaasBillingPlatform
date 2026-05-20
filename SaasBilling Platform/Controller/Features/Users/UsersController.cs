using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasBillingPlatform.API.Common;
using SaasBillingPlatform.Application.Features.Auth.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;
using System.Security.Claims;

namespace SaasBilling_Platform.Controller.Features.Users;

[Route("api/v1/users")]
[Authorize]
public class UsersController : BaseController
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
        => HandleResult(await _userService.GetProfileAsync(GetUserId()));

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        => HandleResult(await _userService.UpdateProfileAsync(GetUserId(), request));

    [HttpDelete("account")]
    public async Task<IActionResult> DeleteAccount()
        => HandleResult(await _userService.DeleteAccountAsync(GetUserId()));

    // Admin endpoints
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllUsers([FromQuery] PagedRequest request)
    => HandleResult(await _userService.GetAllUsersAsync(request));

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateUser(Guid id)
        => HandleResult(await _userService.DeactivateUserAsync(id));

    private Guid GetUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}