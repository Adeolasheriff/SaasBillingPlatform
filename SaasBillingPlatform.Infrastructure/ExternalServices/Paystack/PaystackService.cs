using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Payments.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Payments.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Paystack;

public class PaystackService : IPaymentService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _context;
    private readonly ICacheService _cacheService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly ILogger<PaystackService> _logger;

    public PaystackService(
        HttpClient httpClient,
        IConfiguration configuration,
        AppDbContext context,
        ICacheService cacheService,
        INotificationService notificationService,
        IAuditService auditService,
        ILogger<PaystackService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _context = context;
        _cacheService = cacheService;
        _notificationService = notificationService;
        _auditService = auditService;
        _logger = logger;

        // Set auth header once, reused on every request
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _configuration["Paystack:SecretKey"]);
    }

    public async Task<Result<InitializePaymentResponse>> InitializePaymentAsync(
    InitializePaymentRequest request, Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        var plan = await _context.Plans.FindAsync(request.PlanId);

        if (user is null)
            return Result<InitializePaymentResponse>.Failure("User not found", 404);
        if (plan is null)
            return Result<InitializePaymentResponse>.Failure("Plan not found", 404);

        // Find the pending subscription for this user and plan
        var pendingSubscription = await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.UserId == userId
                && s.PlanId == request.PlanId
                && s.Status == SubscriptionStatus.Pending);

        if (pendingSubscription is null)
            return Result<InitializePaymentResponse>.Failure(
                "No pending subscription found. Please activate a plan first.", 400);

        // Idempotency check
        var idempotencyKey = $"payment:init:{userId}:{request.PlanId}";
        var existingRef = await _cacheService.GetAsync<string>(idempotencyKey);
        if (existingRef is not null)
            return Result<InitializePaymentResponse>.Failure(
                "Payment already initialized. Complete the existing payment.", 409);

        var reference = $"SBP-{Guid.NewGuid():N}".ToUpper();

        // Call Paystack
        var payload = new
        {
            email = user.Email,
            amount = (int)(plan.Price * 100), // kobo
            reference,
            callback_url = request.CallbackUrl,
            metadata = new
            {
                userId = userId.ToString(),
                planId = request.PlanId.ToString(),
                subscriptionId = pendingSubscription.Id.ToString()
            }
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(
            $"{_configuration["Paystack:BaseUrl"]}/transaction/initialize", content);
        var responseString = await response.Content.ReadAsStringAsync();
        _logger.LogInformation("Paystack raw response: {Response}", responseString);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Paystack init failed: {Response}", responseString);
            return Result<InitializePaymentResponse>.Failure("Payment initialization failed", 502);
        }

        var paystackResponse = JsonSerializer.Deserialize<PaystackInitializeResponse>(
            responseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (paystackResponse?.Data is null)
            return Result<InitializePaymentResponse>.Failure("Invalid response from gateway", 502);

        // Save payment linked to the actual pending subscription
        var payment = new Payment
        {
            UserId = userId,
            SubscriptionId = pendingSubscription.Id,
            Reference = reference,
            Amount = plan.Price,
            Status = PaymentStatus.Pending
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        await _cacheService.SetAsync(idempotencyKey, reference, TimeSpan.FromMinutes(30));

        _logger.LogInformation("Payment initialized. Reference: {Reference}", reference);

        return Result<InitializePaymentResponse>.Success(new InitializePaymentResponse
        {
            AuthorizationUrl = paystackResponse.Data.AuthorizationUrl,
            Reference = reference,
            AccessCode = paystackResponse.Data.AccessCode
        });
    }

    public async Task<Result<bool>> VerifyPaymentAsync(string reference)
    {
        // 1. Check idempotency — already processed?
        var idempotencyKey = $"payment:verify:{reference}";
        if (await _cacheService.ExistsAsync(idempotencyKey))
        {
            _logger.LogWarning("Duplicate verify attempt for reference {Reference}", reference);
            return Result<bool>.Success(true); // Already handled, return success
        }

        // 2. Find payment in DB
        var payment = await _context.Payments
            .FirstOrDefaultAsync(p => p.Reference == reference);

        if (payment is null)
            return Result<bool>.Failure("Payment not found", 404);

        if (payment.Status == PaymentStatus.Success)
            return Result<bool>.Success(true); // Already verified

        // 3. Call Paystack verify endpoint
        var response = await _httpClient.GetAsync(
            $"{_configuration["Paystack:BaseUrl"]}/transaction/verify/{reference}");

        var responseString = await response.Content.ReadAsStringAsync();
        var verifyResponse = JsonSerializer.Deserialize<PaystackVerifyResponse>(
            responseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (verifyResponse?.Data is null)
            return Result<bool>.Failure("Could not verify payment", 502);

        // 4. Use DB transaction — payment update + subscription activation must be atomic
        await using var dbTransaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 5. Store raw response for audit trail
            var transaction = new Transaction
            {
                PaymentId = payment.Id,
                Gateway = "Paystack",
                RawResponse = responseString
            };
            _context.Transactions.Add(transaction);

            if (verifyResponse.Data.Status == "success")
            {
                payment.Status = PaymentStatus.Success;

                // 6. Activate subscription
                var subscription = await _context.Subscriptions
                    .FirstOrDefaultAsync(s => s.UserId == payment.UserId
                        && s.Status == SubscriptionStatus.Pending);

                if (subscription is not null)
                {
                    subscription.Status = SubscriptionStatus.Active;
                    subscription.StartDate = DateTime.UtcNow;
                    payment.SubscriptionId = subscription.Id;
                }

                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

                // 7. Store idempotency key — prevent reprocessing
                await _cacheService.SetAsync(idempotencyKey, true, TimeSpan.FromHours(24));

                // 8. Queue notification — non-blocking
                var userEmail = await _context.Users.Where(u => u.Id == payment.UserId)
                 .Select(u => u.Email).FirstOrDefaultAsync();

                if (userEmail is not null)
                {
                    await _notificationService.QueueEmailAsync(new()
                    {
                        To = userEmail,
                        Subject = "Payment Successful",
                        Body = $"<h2>Payment Confirmed</h2>" +
                               $"<p>Your payment of ₦{payment.Amount:N0} was successful.</p>"
                    });
                }

                await _auditService.LogAsync(payment.UserId, "PaymentVerified",
                    "Payment", null, new { reference, Status = "Success" });

                _logger.LogInformation("Payment verified successfully. Reference: {Reference}", reference);
            }
            else
            {
                payment.Status = PaymentStatus.Failed;
                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

                _logger.LogWarning("Payment failed. Reference: {Reference}", reference);
            }

            return Result<bool>.Success(verifyResponse.Data.Status == "success");
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync();
            _logger.LogError(ex, "Error verifying payment {Reference}", reference);
            return Result<bool>.Failure("Payment verification failed", 500);
        }
    }

    public async Task<Result<bool>> HandleWebhookAsync(string rawPayload, string paystackSignature)
    {
        // 1. Verify webhook is genuinely from Paystack
        //    Paystack signs every webhook with your secret key using HMAC SHA512
        var secretKey = _configuration["Paystack:WebhookSecret"]!;
        var computedHash = ComputeHmacSha512(rawPayload, secretKey);

        if (!computedHash.Equals(paystackSignature, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Invalid webhook signature received");
            return Result<bool>.Failure("Invalid signature", 401);
        }

        // 2. Parse the event
        using var doc = JsonDocument.Parse(rawPayload);
        var eventType = doc.RootElement.GetProperty("event").GetString();

        _logger.LogInformation("Webhook received: {EventType}", eventType);

        // 3. Only handle charge.success events
        if (eventType == "charge.success")
        {
            var reference = doc.RootElement
                .GetProperty("data")
                .GetProperty("reference")
                .GetString();

            if (reference is not null)
                await VerifyPaymentAsync(reference);
        }

        return Result<bool>.Success(true);
    }

    private static string ComputeHmacSha512(string payload, string secret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        using var hmac = new HMACSHA512(keyBytes);
        var hash = hmac.ComputeHash(payloadBytes);
        return Convert.ToHexString(hash).ToLower();
    }
}