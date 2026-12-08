using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Interfaces.Services;

public interface ITelemetryService
{
    Task<TelemetryResponse> RecordAsync(
        RecordTelemetryRequest request,
        CancellationToken cancellationToken = default);

    Task<TelemetryResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TelemetryResponse>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default);

    Task<TelemetryResponse?> GetLatestAsync(
        Guid deviceId,
        MetricType metricType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TelemetryResponse>> GetByDateRangeAsync(
        Guid deviceId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);
}
