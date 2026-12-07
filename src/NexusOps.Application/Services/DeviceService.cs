
using NexusOps.Application.DTOs.Devices;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Mappings;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Services;

public sealed class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeviceService(
        IDeviceRepository deviceRepository,
        IUnitOfWork unitOfWork)
    {
        _deviceRepository = deviceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeviceResponse> RegisterAsync(
        RegisterDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var device = new Device(
            request.Name,
            request.Type,
            request.Location);

        await _deviceRepository.AddAsync(
            device, cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return device.ToResponse();
    }

    public async Task<DeviceResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            id, cancellationToken);

        return device.ToResponse();
    }

    public async Task<IReadOnlyList<DeviceResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var devices = await _deviceRepository.GetAllAsync(
            cancellationToken);

        return devices
            .Select(device => device.ToResponse())
            .ToList();
    }

   
    public async Task<DeviceResponse> UpdateAsync(
      Guid id,
      UpdateDeviceRequest request,
      CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
          id, cancellationToken);

        device.UpdateDetails(
            request.Name,
           request.Location);

         _deviceRepository.Update(device);

        await _unitOfWork.SaveChangesAsync(
             cancellationToken);

        return device.ToResponse();
    }


    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            id, cancellationToken);

        _deviceRepository.Delete(device);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<DeviceResponse> ChangeStatusAsync(
        Guid id,
        DeviceStatus status,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            id, cancellationToken);

        device.ChangeStatus(status);

        _deviceRepository.Update(device);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return device.ToResponse();
    }

    public async Task<DeviceResponse> RecordHeartbeatAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            id, cancellationToken);

        device.RecordHeartbeat();

        _deviceRepository.Update(device);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return device.ToResponse();
    }

    private async Task<Device> GetDeviceOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(
            id, cancellationToken);

        return device
            ?? throw new NotFoundException(nameof(Device), id);
    }
}
