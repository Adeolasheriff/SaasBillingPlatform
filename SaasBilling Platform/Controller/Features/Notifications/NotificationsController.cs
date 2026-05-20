using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasBillingPlatform.API.Common;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBilling_Platform.Controller.Features.Notifications;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/notifications")]
[Authorize(Roles = "Admin")]
public class NotificationsController : BaseController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpPost("email")]
    public async Task<IActionResult> SendEmail([FromBody] SendEmailRequest request)
        => HandleResult(await _notificationService.SendEmailAsync(request));

    [HttpPost("sms")]
    public async Task<IActionResult> SendSms([FromBody] SendSmsRequest request)
        => HandleResult(await _notificationService.SendSmsAsync(request));
}