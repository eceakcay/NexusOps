using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NexusOps.API.HealthChecks;

public sealed class RedisHealthCheck
    : IHealthCheck
{
    private readonly IDistributedCache _cache;

    public RedisHealthCheck(
        IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.GetAsync(
                "health:probe",
                cancellationToken);

            return HealthCheckResult.Healthy(
                "Redis is available.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return HealthCheckResult.Degraded(
                "Redis is unavailable. Database fallback is active.");
        }
    }
}
