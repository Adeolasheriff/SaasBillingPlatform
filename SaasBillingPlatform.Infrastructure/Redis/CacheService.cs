using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using SaasBillingPlatform.Application.Interfaces;

namespace SaasBillingPlatform.Infrastructure.Redis;

public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;

    public CacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var value = await _cache.GetStringAsync(key);
            if (value is null) return default;

            return JsonSerializer.Deserialize<T>(value);
        }
        catch
        {
            // Redis is down — graceful degradation, return null
            // System continues working, just without cache
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        try
        {
            var options = new DistributedCacheEntryOptions();

            if (expiry.HasValue)
                options.SetAbsoluteExpiration(expiry.Value);
            else
                options.SetAbsoluteExpiration(TimeSpan.FromMinutes(10)); // Default

            var serialized = JsonSerializer.Serialize(value);
            await _cache.SetStringAsync(key, serialized, options);
        }
        catch
        {
            // Redis is down — swallow exception, continue
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _cache.RemoveAsync(key);
        }
        catch
        {
            // Redis is down — swallow exception
        }
    }

    public async Task<bool> ExistsAsync(string key)
    {
        try
        {
            var value = await _cache.GetStringAsync(key);
            return value is not null;
        }
        catch
        {
            return false;
        }
    }
}