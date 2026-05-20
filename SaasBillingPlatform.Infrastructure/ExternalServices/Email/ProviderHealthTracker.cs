using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaasBillingPlatform.Application.Interfaces;
using StackExchange.Redis;

namespace SaasBillingPlatform.Infrastructure.ExternalServices.Email;

public class ProviderHealthTracker : IProviderHealthTracker
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<ProviderHealthTracker> _logger;
    private readonly IConfiguration _configuration;

    // Config keys
    private int FailureThreshold =>
        int.Parse(_configuration["EmailProvider:CircuitBreaker:FailureThreshold"] ?? "5");
    private int CircuitOpenSeconds =>
        int.Parse(_configuration["EmailProvider:CircuitBreaker:OpenSeconds"] ?? "30");
    private int HealthWindowSeconds =>
        int.Parse(_configuration["EmailProvider:HealthWindowSeconds"] ?? "3600");

    public ProviderHealthTracker(
        IConnectionMultiplexer redis,
        ILogger<ProviderHealthTracker> logger,
        IConfiguration configuration)
    {
        _redis = redis;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task RecordSuccessAsync(string providerName)
    {
        var db = _redis.GetDatabase();
        var key = $"email:health:{providerName}:successes";
        await db.StringIncrementAsync(key);
        await db.KeyExpireAsync(key, TimeSpan.FromSeconds(HealthWindowSeconds));

        // If circuit was half-open, close it on success
        var circuitKey = $"email:circuit:{providerName}";
        var state = await db.StringGetAsync(circuitKey);
        if (state == "half-open")
        {
            await CloseCircuitAsync(providerName);
            _logger.LogInformation("Circuit closed for {Provider} after success", providerName);
        }
    }

    public async Task RecordFailureAsync(string providerName)
    {
        var db = _redis.GetDatabase();

        // Increment failure counter
        var failureKey = $"email:health:{providerName}:failures";
        var failures = await db.StringIncrementAsync(failureKey);
        await db.KeyExpireAsync(failureKey, TimeSpan.FromSeconds(HealthWindowSeconds));

        // Open circuit if threshold breached
        if (failures >= FailureThreshold)
        {
            await OpenCircuitAsync(providerName);
            _logger.LogWarning(
                "Circuit opened for {Provider} after {Failures} failures",
                providerName, failures);
        }
    }

    public async Task<double> GetHealthScoreAsync(string providerName)
    {
        var db = _redis.GetDatabase();
        var successKey = $"email:health:{providerName}:successes";
        var failureKey = $"email:health:{providerName}:failures";

        var successes = (double)(await db.StringGetAsync(successKey));
        var failures = (double)(await db.StringGetAsync(failureKey));
        var total = successes + failures;

        if (total == 0) return 100.0; // No data = assume healthy

        return (successes / total) * 100;
    }
    public async Task<bool> IsCircuitOpenAsync(string providerName)
    {
        var db = _redis.GetDatabase();
        var circuitKey = $"email:circuit:{providerName}";
        var state = await db.StringGetAsync(circuitKey);

       // Key = "open"   circuit is open, block provider
        // Key missing  TTL expired, half-open state, allow ONE test request
        // Key = anything else → treat as closed
        return state == "open";
    }
    public async Task OpenCircuitAsync(string providerName)
    {
        var db = _redis.GetDatabase();
        var circuitKey = $"email:circuit:{providerName}";

        // Set to "open" with TTL
        // When TTL expires Redis deletes the key automatically
        // Missing key = half-open state — one request allowed through
        await db.StringSetAsync(circuitKey, "open",
            TimeSpan.FromSeconds(CircuitOpenSeconds));

    }

    public async Task CloseCircuitAsync(string providerName)
    {
        var db = _redis.GetDatabase();
        await db.KeyDeleteAsync($"email:circuit:{providerName}");
        await db.KeyDeleteAsync($"email:circuit:{providerName}:halfopen");
        _logger.LogInformation("Circuit closed for provider {Provider}", providerName);
    }
}