using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using SaasBillingPlatform.Application.Features.Notifications.DTOs;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class SmartEmailDispatcher
{
    private readonly IEnumerable<IEmailSender> _senders;
    private readonly IProviderHealthTracker _healthTracker;
    private readonly ILogger<SmartEmailDispatcher> _logger;
    private readonly IConfiguration _configuration;

    // SemaphoreSlim — limits concurrent email sends globally
    // Prevents overwhelming SMTP server under burst traffic
    private static readonly SemaphoreSlim _sendThrottle = new(10, 10); // max 10 concurrent

    private int MaxRetries =>
        int.Parse(_configuration["EmailProvider:Retry:MaxAttempts"] ?? "3");

    private int RetryBaseDelaySeconds =>
        int.Parse(_configuration["EmailProvider:Retry:BaseDelaySeconds"] ?? "2");

    public SmartEmailDispatcher(
        IEnumerable<IEmailSender> senders,
        IProviderHealthTracker healthTracker,
        ILogger<SmartEmailDispatcher> logger,
        IConfiguration configuration)
    {
        _senders = senders;
        _healthTracker = healthTracker;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<(bool Success, string? UsedProvider, string? Error)>  DispatchAsync(SendEmailRequest request) {
        // Select providers sorted by priority and health
        var orderedProviders = await GetOrderedProvidersAsync();

        if (orderedProviders.Count == 0)
        {
            _logger.LogError("No healthy email providers available");
            return (false, null, "No healthy providers available");
        }

        foreach (var sender in orderedProviders)
        {
            // Check circuit breaker before attempting
            if (await _healthTracker.IsCircuitOpenAsync(sender.Name))
            {
                _logger.LogWarning("Circuit open for {Provider} — skipping", sender.Name);
                continue;
            }

            var result = await SendWithPolicyAsync(sender, request);

            if (result.Success)
                return (true, sender.Name, null);

            _logger.LogWarning(
                "Provider {Provider} failed. Trying next. Error: {Error}",
                sender.Name, result.Error);
        }

        return (false, null, "All providers failed after retries");
    }

    private async Task<(bool Success, string? Error)> SendWithPolicyAsync(
        IEmailSender sender, SendEmailRequest request)
    {
        // Polly retry policy with exponential backoff
        var retryPipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = MaxRetries,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromSeconds(RetryBaseDelaySeconds),
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Retry {Attempt} for provider {Provider}. Delay: {Delay}ms",
                        args.AttemptNumber, sender.Name,
                        args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();

        string? lastError = null;
        var succeeded = false;

        await _sendThrottle.WaitAsync(); // acquire semaphore slot
        try
        {
            await retryPipeline.ExecuteAsync(async cancellationToken =>
            {
                var result = await sender.SendAsync(request);

                if (result.IsSuccess)
                {
                    await _healthTracker.RecordSuccessAsync(sender.Name);
                    succeeded = true;
                }
                else
                {
                    await _healthTracker.RecordFailureAsync(sender.Name);
                    lastError = result.Error;

                    // Throw so Polly knows to retry
                    throw new Exception(result.Error);
                }
            }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            lastError = ex.Message;
            await _healthTracker.RecordFailureAsync(sender.Name);
        }
        finally
        {
            _sendThrottle.Release(); // always release semaphore
        }

        return (succeeded, lastError);
    }

    private async Task<List<IEmailSender>> GetOrderedProvidersAsync()
    {
        var providers = new List<(IEmailSender Sender, double HealthScore)>();

        foreach (var sender in _senders.OrderBy(s => s.Priority))
        {
            var score = await _healthTracker.GetHealthScoreAsync(sender.Name);
            providers.Add((sender, score));

            _logger.LogDebug(
                "Provider {Name} health score: {Score:F1}%", sender.Name, score);
        }

        // Sort by health score descending — healthiest provider first
        return providers
            .OrderByDescending(p => p.HealthScore)
            .Select(p => p.Sender)
            .ToList();
    }
}