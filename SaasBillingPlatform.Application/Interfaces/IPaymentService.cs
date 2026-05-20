using SaasBillingPlatform.Application.Features.Payments.DTOs;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Application.Interfaces;

public interface IPaymentService
{
    Task<Result<InitializePaymentResponse>> InitializePaymentAsync(InitializePaymentRequest request, Guid userId);
    Task<Result<bool>> VerifyPaymentAsync(string reference);
    Task<Result<bool>> HandleWebhookAsync(string rawPayload, string paystackSignature);
}