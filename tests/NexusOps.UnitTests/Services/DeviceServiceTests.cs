
using Moq;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using Xunit;

namespace NexusOps.UnitTests.Services;

public class DeviceServiceTests
{
    private readonly Mock<IDeviceRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly DeviceService _service;

    public DeviceServiceTests()
    {
        _repositoryMock = new Mock<IDeviceRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _service = new DeviceService(
            _repositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_ShouldRegisterDevice()
    {
        // Arrange
        var request = new RegisterDeviceRequest(
            "Sensor 01",
            DeviceType.TemperatureSensor,
            "Ankara");

        _repositoryMock
            .Setup(r => r.AddAsync(
                It.IsAny<Device>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _service.RegisterAsync(request);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Type, result.Type);
        Assert.Equal(request.Location, result.Location);
        Assert.Equal(DeviceStatus.Offline, result.Status);

        _repositoryMock.Verify(
            r => r.AddAsync(
                It.Is<Device>(d =>
                    d.Id == result.Id &&
                    d.Name == request.Name &&
                    d.Type == request.Type &&
                    d.Location == request.Location),
                It.IsAny<CancellationToken>()),
            Times.Once);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidName_ShouldThrowException()
    {
        var request = new RegisterDeviceRequest(
            "",
            DeviceType.TemperatureSensor,
            "Ankara");

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.RegisterAsync(request));

        _repositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Device>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task GetByIdAsync_WhenDeviceExists_ShouldReturnDevice()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var result = await _service.GetByIdAsync(device.Id);

        Assert.Equal(device.Id, result.Id);
        Assert.Equal(device.Name, result.Name);
        Assert.Equal(device.Location, result.Location);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task GetByIdAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetByIdAsync(id));
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllDevices()
    {
        IReadOnlyList<Device> devices = new List<Device>
        {
            CreateDevice(),
            new Device(
                "Sensor 02",
                DeviceType.PressureSensor,
                "Istanbul")
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(devices);

        var result = await _service.GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(devices[0].Id, result[0].Id);
        Assert.Equal(devices[1].Id, result[1].Id);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task GetAllAsync_WhenNoDevicesExist_ShouldReturnEmptyList()
    {
        _repositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Device>());

        var result = await _service.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateDevice()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var request = new UpdateDeviceRequest(
            "Updated Sensor",
            "Istanbul");

        var result = await _service.UpdateAsync(
            device.Id, request);

        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Location, result.Location);
        Assert.NotNull(result.UpdatedAt);

        _repositoryMock.Verify(
            r => r.Update(device),
            Times.Once);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task UpdateAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var id = Guid.NewGuid();

        var request = new UpdateDeviceRequest(
            "Updated Sensor",
            "Istanbul");

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(id, request));

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteDevice()
    {
        var device = CreateDevice();

        SetupDevice(device);

        await _service.DeleteAsync(device.Id);

        _repositoryMock.Verify(
            r => r.Delete(device),
            Times.Once);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task DeleteAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.DeleteAsync(id));

        _repositoryMock.Verify(
            r => r.Delete(It.IsAny<Device>()),
            Times.Never);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task ChangeStatusAsync_ShouldUpdateDeviceStatus()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var result = await _service.ChangeStatusAsync(
            device.Id,
            DeviceStatus.Maintenance);

        Assert.Equal(
            DeviceStatus.Maintenance,
            result.Status);

        _repositoryMock.Verify(
            r => r.Update(device),
            Times.Once);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task RecordHeartbeatAsync_ShouldSetDeviceOnline()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var result = await _service.RecordHeartbeatAsync(
            device.Id);

        Assert.Equal(DeviceStatus.Online, result.Status);
        Assert.NotNull(result.LastSeenAt);

        _repositoryMock.Verify(
            r => r.Update(device),
            Times.Once);

        VerifySaveChanges(Times.Once());
    }

    private void SetupDevice(Device device)
    {
        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                device.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            times);
    }

    private static Device CreateDevice()
    {
        return new Device(
            "Sensor 01",
            DeviceType.TemperatureSensor,
            "Ankara");
    }


    [Fact]
    public async Task UpdateAsync_WithInvalidLocation_ShouldNotModifyDevice()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var request = new UpdateDeviceRequest(
            "Updated Sensor",
            "");

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.UpdateAsync(device.Id, request));

        Assert.Equal("Sensor 01", device.Name);
        Assert.Equal("Ankara", device.Location);

        _repositoryMock.Verify(
            r => r.Update(It.IsAny<Device>()),
            Times.Never);

        VerifySaveChanges(Times.Never());
    }


    [Fact]
    public async Task RegisterAsync_ShouldForwardCancellationToken()
    {
        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationTokenSource.Token;

        var request = new RegisterDeviceRequest(
            "Sensor 01",
            DeviceType.TemperatureSensor,
            "Ankara");

        _repositoryMock
            .Setup(r => r.AddAsync(
                It.IsAny<Device>(),
                cancellationToken))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(
                cancellationToken))
            .ReturnsAsync(1);

        await _service.RegisterAsync(
            request,
            cancellationToken);

        _repositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Device>(),
                cancellationToken),
            Times.Once);

        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                cancellationToken),
            Times.Once);
    }

}
