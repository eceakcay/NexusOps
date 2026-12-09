using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NexusOps.Application.Interfaces.Caching;

namespace NexusOps.Infrastructure.Caching;

public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;

    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        IDistributedCache cache,
        ILogger<RedisCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
        where T : class
    {
        try
        {
            var cachedValue = await _cache.GetStringAsync(
                key,
                cancellationToken);

            if (cachedValue is null)
            {
                _logger.LogDebug(
                    "Cache MISS: {CacheKey}",
                    key);

                return null;
            }

            var result = JsonSerializer.Deserialize<T>(
                cachedValue,
                JsonOptions);

            _logger.LogDebug(
                "Cache HIT: {CacheKey}",
                key);

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache read failed: {CacheKey}",
                key);

            return null;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
        where T : class
    {
        try
        {
            var serializedValue =
                JsonSerializer.Serialize(
                    value,
                    JsonOptions);

            var options =
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow =
                        expiration
                };

            await _cache.SetStringAsync(
                key,
                serializedValue,
                options,
                cancellationToken);

            _logger.LogDebug(
                "Cache SET: {CacheKey}",
                key);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache write failed: {CacheKey}",
                key);
        }
    }

    public async Task RemoveAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(
                key,
                cancellationToken);

            _logger.LogDebug(
                "Cache INVALIDATED: {CacheKey}",
                key);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache invalidation failed: {CacheKey}",
                key);
        }
    }
}
