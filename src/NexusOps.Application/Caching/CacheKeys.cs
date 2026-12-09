using NexusOps.Domain.Enums;

namespace NexusOps.Application.Caching;

public static class CacheKeys
{
    public static string LatestTelemetry(
        Guid deviceId,
        MetricType metricType)
    {
        return $"telemetry:latest:{deviceId:D}:{(int)metricType}";
    }
}
