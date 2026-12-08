using NexusOps.Application.DTOs.Alerts;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Interfaces.Services;

public interface IAlertService
{
    Task<AlertResponse> CreateAsync(
        CreateAlertRequest request,
        CancellationToken cancellationToken = default);

    Task<AlertResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertResponse>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertResponse>> GetByStatusAsync(
        AlertStatus status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertResponse>> GetBySeverityAsync(
        AlertSeverity severity,
        CancellationToken cancellationToken = default);

    Task<AlertResponse> AcknowledgeAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<AlertResponse> ResolveAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
