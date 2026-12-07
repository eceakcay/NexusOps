
using NexusOps.Application.DTOs.Devices;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Interfaces.Services;

public interface IDeviceService
{
    Task<DeviceResponse> RegisterAsync(
        RegisterDeviceRequest request,
        CancellationToken cancellationToken = default);

    Task<DeviceResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeviceResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<DeviceResponse> UpdateAsync(
        Guid id,
        UpdateDeviceRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<DeviceResponse> ChangeStatusAsync(
        Guid id,
        DeviceStatus status,
        CancellationToken cancellationToken = default);

    Task<DeviceResponse> RecordHeartbeatAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
