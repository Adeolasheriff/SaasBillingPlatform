using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Common;
using System.Net;
using System.Net.Mail;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class SmtpEmailSender : IEmailSender
{

    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;
    public string Name => "SMTP";
    public int Priority => 1;           // First choice
    public decimal CostPerEmail => 0m;  // Free

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<bool>> SendAsync(SendEmailRequest request)
    {
        try
        {
            using var client = new SmtpClient(
                _configuration["Smtp:Host"]!,
                int.Parse(_configuration["Smtp:Port"]!))
            {
                Credentials = new NetworkCredential(
                    _configuration["Smtp:Username"]!,
                    _configuration["Smtp:Password"]!),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(
               _configuration["Smtp:FromEmail"]!, "SaaS Billing Platform"),
                Subject = request.Subject,
                Body = request.Body,
                IsBodyHtml = request.IsHtml
            };
            mail.To.Add(request.To);

            await client.SendMailAsync(mail);
            _logger.LogInformation("SMTP sent to {Email}", request.To);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMTP failed for {Email}", request.To);
            return Result<bool>.Failure(ex.Message, 500);
        }
    }
}