using Moq;
using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using NexusOps.Application.Interfaces.Services;
using Xunit;

namespace NexusOps.UnitTests.Services;

public class TelemetryServiceTests
{
    private readonly Mock<IDeviceRepository> _deviceRepositoryMock;
    private readonly Mock<ITelemetryRepository> _telemetryRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IAlertEvaluationService> _alertEvaluationServiceMock;

    private readonly TelemetryService _service;

    public TelemetryServiceTests()
    {
        _deviceRepositoryMock = new Mock<IDeviceRepository>();
        _telemetryRepositoryMock = new Mock<ITelemetryRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _alertEvaluationServiceMock =
            new Mock<IAlertEvaluationService>();

        _alertEvaluationServiceMock
            .Setup(s => s.EvaluateAsync(
                It.IsAny<Telemetry>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _service = new TelemetryService(
            _deviceRepositoryMock.Object,
            _telemetryRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _alertEvaluationServiceMock.Object);
    }


    [Fact]
    public async Task RecordAsync_WithValidRequest_ShouldRecordTelemetry()
    {
        // Arrange
        var device = CreateDevice();

        SetupDevice(device);

        var request = new RecordTelemetryRequest(
            device.Id,
            MetricType.Temperature,
            85.5,
            DateTime.UtcNow);

        // Act
        var result = await _service.RecordAsync(request);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(device.Id, result.DeviceId);
        Assert.Equal(request.MetricType, result.MetricType);
        Assert.Equal(request.Value, result.Value);
        Assert.Equal(request.Timestamp, result.Timestamp);

        Assert.Equal(DeviceStatus.Online, device.Status);
        Assert.NotNull(device.LastSeenAt);

        _telemetryRepositoryMock.Verify(
            r => r.AddAsync(
                It.Is<Telemetry>(t =>
                    t.Id == result.Id &&
                    t.DeviceId == request.DeviceId &&
                    t.MetricType == request.MetricType &&
                    t.Value == request.Value &&
                    t.Timestamp == request.Timestamp),
                It.IsAny<CancellationToken>()),
            Times.Once());

        _deviceRepositoryMock.Verify(
            r => r.Update(device),
            Times.Once());

        _alertEvaluationServiceMock.Verify(
    s => s.EvaluateAsync(
        It.Is<Telemetry>(t =>
            t.Id == result.Id &&
            t.DeviceId == request.DeviceId &&
            t.MetricType == request.MetricType &&
            t.Value == request.Value),
        It.IsAny<CancellationToken>()),
    Times.Once());


        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task RecordAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var request = new RecordTelemetryRequest(
            Guid.NewGuid(),
            MetricType.Temperature,
            85.5,
            DateTime.UtcNow);

        SetupMissingDevice(request.DeviceId);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RecordAsync(request));

        VerifyNoWrites();
    }

    [Fact]
    public async Task RecordAsync_WithIncompatibleMetric_ShouldThrowException()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var request = new RecordTelemetryRequest(
            device.Id,
            MetricType.Pressure,
            100,
            DateTime.UtcNow);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.RecordAsync(request));

        Assert.Equal(DeviceStatus.Offline, device.Status);
        Assert.Null(device.LastSeenAt);

        VerifyNoWrites();
    }

    [Fact]
    public async Task RecordAsync_WithInvalidValue_ShouldThrowException()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var request = new RecordTelemetryRequest(
            device.Id,
            MetricType.Temperature,
            -300,
            DateTime.UtcNow);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.RecordAsync(request));

        Assert.Equal(DeviceStatus.Offline, device.Status);
        Assert.Null(device.LastSeenAt);

        VerifyNoWrites();
    }

    [Theory]
    [InlineData(DeviceType.TemperatureSensor, MetricType.Temperature, 25.5)]
    [InlineData(DeviceType.PressureSensor, MetricType.Pressure, 100)]
    [InlineData(DeviceType.EnergyMeter, MetricType.Energy, 250)]
    [InlineData(DeviceType.HumiditySensor, MetricType.Humidity, 60)]
    [InlineData(DeviceType.MotionSensor, MetricType.Motion, 1)]
    public async Task RecordAsync_WithCompatibleMetric_ShouldSucceed(
        DeviceType deviceType,
        MetricType metricType,
        double value)
    {
        var device = new Device(
            "Test Device",
            deviceType,
            "Ankara");

        SetupDevice(device);

        var request = new RecordTelemetryRequest(
            device.Id,
            metricType,
            value,
            DateTime.UtcNow);

        var result = await _service.RecordAsync(request);

        Assert.Equal(metricType, result.MetricType);
        Assert.Equal(value, result.Value);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task GetByIdAsync_WhenTelemetryExists_ShouldReturnTelemetry()
    {
        var device = CreateDevice();
        var telemetry = CreateTelemetry(device.Id);

        _telemetryRepositoryMock
            .Setup(r => r.GetByIdAsync(
                telemetry.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(telemetry);

        var result = await _service.GetByIdAsync(
            telemetry.Id);

        Assert.Equal(telemetry.Id, result.Id);
        Assert.Equal(telemetry.DeviceId, result.DeviceId);
        Assert.Equal(telemetry.Value, result.Value);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByIdAsync_WhenTelemetryDoesNotExist_ShouldThrowException()
    {
        var id = Guid.NewGuid();

        _telemetryRepositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Telemetry?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetByIdAsync(id));

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDeviceIdAsync_ShouldReturnTelemetryRecords()
    {
        var device = CreateDevice();

        SetupDevice(device);

        IReadOnlyList<Telemetry> records = new List<Telemetry>
        {
            CreateTelemetry(device.Id, 25.5),
            CreateTelemetry(device.Id, 30.2)
        };

        _telemetryRepositoryMock
            .Setup(r => r.GetByDeviceIdAsync(
                device.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);

        var result = await _service.GetByDeviceIdAsync(
            device.Id);

        Assert.Equal(2, result.Count);
        Assert.Equal(records[0].Id, result[0].Id);
        Assert.Equal(records[1].Id, result[1].Id);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDeviceIdAsync_WhenNoRecordsExist_ShouldReturnEmptyList()
    {
        var device = CreateDevice();

        SetupDevice(device);

        _telemetryRepositoryMock
            .Setup(r => r.GetByDeviceIdAsync(
                device.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Telemetry>());

        var result = await _service.GetByDeviceIdAsync(
            device.Id);

        Assert.Empty(result);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetLatestAsync_ShouldReturnLatestTelemetry()
    {
        var device = CreateDevice();
        var telemetry = CreateTelemetry(device.Id, 42.5);

        SetupDevice(device);

        _telemetryRepositoryMock
            .Setup(r => r.GetLatestAsync(
                device.Id,
                MetricType.Temperature,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(telemetry);

        var result = await _service.GetLatestAsync(
            device.Id,
            MetricType.Temperature);

        Assert.NotNull(result);
        Assert.Equal(telemetry.Id, result.Id);
        Assert.Equal(42.5, result.Value);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetLatestAsync_WhenNoRecordsExist_ShouldReturnNull()
    {
        var device = CreateDevice();

        SetupDevice(device);

        _telemetryRepositoryMock
            .Setup(r => r.GetLatestAsync(
                device.Id,
                MetricType.Temperature,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Telemetry?)null);

        var result = await _service.GetLatestAsync(
            device.Id,
            MetricType.Temperature);

        Assert.Null(result);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetLatestAsync_WithIncompatibleMetric_ShouldThrowException()
    {
        var device = CreateDevice();

        SetupDevice(device);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetLatestAsync(
                device.Id,
                MetricType.Pressure));

        _telemetryRepositoryMock.Verify(
            r => r.GetLatestAsync(
                It.IsAny<Guid>(),
                It.IsAny<MetricType>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task GetByDateRangeAsync_WithValidRange_ShouldReturnRecords()
    {
        var device = CreateDevice();

        SetupDevice(device);

        var endDate = DateTime.UtcNow;
        var startDate = endDate.AddDays(-1);

        IReadOnlyList<Telemetry> records = new List<Telemetry>
        {
            new Telemetry(
                device.Id,
                MetricType.Temperature,
                28.5,
                startDate.AddHours(2))
        };

        _telemetryRepositoryMock
            .Setup(r => r.GetByDateRangeAsync(
                device.Id,
                startDate,
                endDate,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);

        var result = await _service.GetByDateRangeAsync(
            device.Id,
            startDate,
            endDate);

        Assert.Single(result);
        Assert.Equal(records[0].Id, result[0].Id);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDateRangeAsync_WithInvalidRange_ShouldThrowException()
    {
        var device = CreateDevice();

        var startDate = DateTime.UtcNow;
        var endDate = startDate.AddDays(-1);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetByDateRangeAsync(
                device.Id,
                startDate,
                endDate));

        VerifyNoDateRangeQuery();
    }

    [Fact]
    public async Task GetByDateRangeAsync_WithNonUtcDate_ShouldThrowException()
    {
        var device = CreateDevice();

        var startDate = DateTime.Now;
        var endDate = startDate.AddDays(1);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetByDateRangeAsync(
                device.Id,
                startDate,
                endDate));

        VerifyNoDateRangeQuery();
    }

    [Fact]
    public async Task RecordAsync_ShouldForwardCancellationToken()
    {
        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationTokenSource.Token;

        var device = CreateDevice();

        SetupDevice(device);

        var request = new RecordTelemetryRequest(
            device.Id,
            MetricType.Temperature,
            25.5,
            DateTime.UtcNow);

        await _service.RecordAsync(
            request,
            cancellationToken);

        _deviceRepositoryMock.Verify(
            r => r.GetByIdAsync(
                device.Id,
                cancellationToken),
            Times.Once());

        _telemetryRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Telemetry>(),
                cancellationToken),
            Times.Once());

        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                cancellationToken),
            Times.Once());

        _alertEvaluationServiceMock.Verify(
s => s.EvaluateAsync(
    It.IsAny<Telemetry>(),
    cancellationToken),
Times.Once());
    }

    private void SetupDevice(Device device)
    {
        _deviceRepositoryMock
            .Setup(r => r.GetByIdAsync(
                device.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);
    }

    private void SetupMissingDevice(Guid deviceId)
    {
        _deviceRepositoryMock
            .Setup(r => r.GetByIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            times);
    }

    private void VerifyNoWrites()
    {
        _telemetryRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Telemetry>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        _deviceRepositoryMock.Verify(
            r => r.Update(It.IsAny<Device>()),
            Times.Never());

        _alertEvaluationServiceMock.Verify(
            s => s.EvaluateAsync(
                It.IsAny<Telemetry>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifySaveChanges(Times.Never());
    }


    private void VerifyNoDateRangeQuery()
    {
        _telemetryRepositoryMock.Verify(
            r => r.GetByDateRangeAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifyNoWrites();
    }

    private static Device CreateDevice()
    {
        return new Device(
            "Temperature Sensor 01",
            DeviceType.TemperatureSensor,
            "Ankara");
    }

    private static Telemetry CreateTelemetry(
        Guid deviceId,
        double value = 25.5)
    {
        return new Telemetry(
            deviceId,
            MetricType.Temperature,
            value,
            DateTime.UtcNow);
    }
}
