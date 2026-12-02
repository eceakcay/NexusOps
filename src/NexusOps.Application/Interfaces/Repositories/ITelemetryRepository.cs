using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Interfaces.Repositories;

public interface ITelemetryRepository
{
    Task<Telemetry?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Telemetry>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default);

    Task<Telemetry?> GetLatestAsync(
        Guid deviceId,
        MetricType metricType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Telemetry>> GetByDateRangeAsync(
        Guid deviceId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Telemetry telemetry,
        CancellationToken cancellationToken = default);
}
