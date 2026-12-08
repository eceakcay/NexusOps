using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Interfaces.Repositories;

public interface IAlertRepository
{
    Task<Alert?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> GetByStatusAsync(
        AlertStatus status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> GetBySeverityAsync(
        AlertSeverity severity,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Alert alert,
        CancellationToken cancellationToken = default);

    void Update(Alert alert);
}
