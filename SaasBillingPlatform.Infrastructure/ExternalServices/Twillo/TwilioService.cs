using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;
using SaasBillingPlatform.Core.Features.Notifications.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;
using Twilio;
using Twilio.Rest.Api.V2010.Account;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Twillo;

public class TwilioService
{
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _context;
    private readonly ILogger<TwilioService> _logger;

    public TwilioService(
        IConfiguration configuration,
        AppDbContext context,
        ILogger<TwilioService> logger)
    {
        _configuration = configuration;
        _context = context;
        _logger = logger;

        // Initialize Twilio client once
        TwilioClient.Init(
            _configuration["Twilio:AccountSid"],
            _configuration["Twilio:AuthToken"]);
    }

    public async Task<Result<bool>> SendSmsAsync(SendSmsRequest request)
    {
        try
        {
            var message = await MessageResource.CreateAsync(
                body: request.Message,
                from: new Twilio.Types.PhoneNumber(_configuration["Twilio:FromNumber"]),
                to: new Twilio.Types.PhoneNumber(request.To)
            );

            // 2. Check Twilio response status
            if (message.ErrorCode != null)
            {

                _logger.LogError("Twilio SMS failed to {Phone}. Error: {Error}",
                    request.To, message.ErrorMessage);
                return Result<bool>.Failure("SMS sending failed", 500);
            }

            _logger.LogInformation("SMS sent to {Phone}. SID: {Sid}", request.To, message.Sid);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMS to {Phone}", request.To);
            return Result<bool>.Failure("SMS sending failed", 500);
        }
    }
}