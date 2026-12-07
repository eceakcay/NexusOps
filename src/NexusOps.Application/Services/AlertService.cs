using NexusOps.Application.DTOs.Alerts;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Mappings;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;

namespace NexusOps.Application.Services;

public sealed class AlertService : IAlertService
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IAlertRepository _alertRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AlertService(
        IDeviceRepository deviceRepository,
        IAlertRepository alertRepository,
        IUnitOfWork unitOfWork)
    {
        _deviceRepository = deviceRepository;
        _alertRepository = alertRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<AlertResponse> CreateAsync(
        CreateAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureDeviceExistsAsync(
            request.DeviceId, cancellationToken);

        var alert = new Alert(
            request.DeviceId,
            request.Message,
            request.Severity);

        await _alertRepository.AddAsync(
            alert, cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return alert.ToResponse();
    }

    public async Task<AlertResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var alert = await GetAlertOrThrowAsync(
            id, cancellationToken);

        return alert.ToResponse();
    }

    public async Task<IReadOnlyList<AlertResponse>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDeviceExistsAsync(
            deviceId, cancellationToken);

        var alerts =
            await _alertRepository.GetByDeviceIdAsync(
                deviceId, cancellationToken);

        return alerts
            .Select(alert => alert.ToResponse())
            .ToList();
    }

    public async Task<IReadOnlyList<AlertResponse>> GetByStatusAsync(
        AlertStatus status,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainException(
                "Invalid alert status.");
        }

        var alerts =
            await _alertRepository.GetByStatusAsync(
                status, cancellationToken);

        return alerts
            .Select(alert => alert.ToResponse())
            .ToList();
    }

    public async Task<IReadOnlyList<AlertResponse>> GetBySeverityAsync(
        AlertSeverity severity,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(severity))
        {
            throw new DomainException(
                "Invalid alert severity.");
        }

        var alerts =
            await _alertRepository.GetBySeverityAsync(
                severity, cancellationToken);

        return alerts
            .Select(alert => alert.ToResponse())
            .ToList();
    }

    public async Task<AlertResponse> AcknowledgeAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var alert = await GetAlertOrThrowAsync(
            id, cancellationToken);

        alert.Acknowledge();

        _alertRepository.Update(alert);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return alert.ToResponse();
    }

    public async Task<AlertResponse> ResolveAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var alert = await GetAlertOrThrowAsync(
            id, cancellationToken);

        alert.Resolve();

        _alertRepository.Update(alert);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return alert.ToResponse();
    }

    private async Task<Alert> GetAlertOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var alert = await _alertRepository.GetByIdAsync(
            id, cancellationToken);

        return alert
            ?? throw new NotFoundException(nameof(Alert), id);
    }

    private async Task EnsureDeviceExistsAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        var exists = await _deviceRepository.ExistsAsync(
            deviceId, cancellationToken);

        if (!exists)
        {
            throw new NotFoundException(
                nameof(Device), deviceId);
        }
    }
}
