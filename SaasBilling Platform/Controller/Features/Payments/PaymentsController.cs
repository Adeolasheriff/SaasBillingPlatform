using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasBillingPlatform.API.Common;
using SaasBillingPlatform.Application.Features.Payments.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using System.Security.Claims;

namespace SaasBilling_Platform.Controller.Features.Payments;

//[Route("api/payments")]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/payments")]
public class PaymentsController : BaseController
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPaymentService paymentService,
        ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpPost("initialize")]
    [Authorize]
    public async Task<IActionResult> Initialize([FromBody] InitializePaymentRequest request)
        => HandleResult(await _paymentService.InitializePaymentAsync(request, GetUserId()));

    [HttpGet("verify/{reference}")]
    [Authorize]
    public async Task<IActionResult> Verify(string reference)
        => HandleResult(await _paymentService.VerifyPaymentAsync(reference));

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook()
    {
        using var reader = new StreamReader(Request.Body);
        var rawPayload = await reader.ReadToEndAsync();
        var signature = Request.Headers["x-paystack-signature"].FirstOrDefault();

        if (string.IsNullOrEmpty(signature))
        {
            _logger.LogWarning("Webhook received without signature");
            return BadRequest();
        }

        await _paymentService.HandleWebhookAsync(rawPayload, signature);

        // Always 200 to Paystack regardless of outcome
        return Ok();
    }

    private Guid GetUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}