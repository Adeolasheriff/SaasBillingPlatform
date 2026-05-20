using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class SendGridEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SendGridEmailSender> _logger;

    public string Name => "SendGrid";
    public int Priority => 2;                // Fallback
    public decimal CostPerEmail => 0.001m;   // $0.001 per email

    public SendGridEmailSender(
        IConfiguration configuration,
        ILogger<SendGridEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<bool>> SendAsync(SendEmailRequest request)
    {
        try
        {
            var client = new SendGridClient(_configuration["SendGrid:ApiKey"]);
            var message = new SendGridMessage
            {
                From = new EmailAddress(
                    _configuration["SendGrid:FromEmail"],
                    _configuration["SendGrid:FromName"]),
                Subject = request.Subject,
                HtmlContent = request.Body
            };
            message.AddTo(new EmailAddress(request.To));

            var response = await client.SendEmailAsync(message);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Body.ReadAsStringAsync();
                _logger.LogError("SendGrid failed. Status: {Status}, Body: {Body}",
                    response.StatusCode, body);
                return Result<bool>.Failure($"SendGrid failed: {response.StatusCode}", 500);
            }

            _logger.LogInformation("SendGrid sent to {Email}", request.To);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SendGrid exception for {Email}", request.To);
            return Result<bool>.Failure(ex.Message, 500);
        }
    }
}