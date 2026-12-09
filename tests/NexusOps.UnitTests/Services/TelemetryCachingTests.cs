using Moq;
using NexusOps.Application.Caching;
using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Caching;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Mappings;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using Xunit;

namespace NexusOps.UnitTests.Services;

public sealed class TelemetryCachingTests
{
    private readonly Mock<IDeviceRepository>
        _deviceRepositoryMock = new();

    private readonly Mock<ITelemetryRepository>
        _telemetryRepositoryMock = new();

    private readonly Mock<IUnitOfWork>
        _unitOfWorkMock = new();

    private readonly Mock<IAlertEvaluationService>
        _alertEvaluationServiceMock = new();

    private readonly Mock<ICacheService>
        _cacheServiceMock = new();

    private readonly Device _device;

    private readonly TelemetryService _service;

    public TelemetryCachingTests()
    {
        _device = new Device(
            "Cache Test Sensor",
            DeviceType.TemperatureSensor,
            "Test Factory");

        _deviceRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                _device.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(_device);

        _alertEvaluationServiceMock
            .Setup(service => service.EvaluateAsync(
                It.IsAny<Telemetry>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _service = new TelemetryService(
            _deviceRepositoryMock.Object,
            _telemetryRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _alertEvaluationServiceMock.Object,
            _cacheServiceMock.Object);
    }

    [Fact]
    public async Task GetLatestAsync_ShouldReturnCachedTelemetry_WhenCacheHit()
    {
        var telemetry = CreateTelemetry();

        var cachedResponse = telemetry.ToResponse();

        var cacheKey = GetCacheKey();

        _cacheServiceMock
            .Setup(cache => cache.GetAsync<TelemetryResponse>(
                cacheKey,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var result = await _service.GetLatestAsync(
            _device.Id,
            MetricType.Temperature);

        Assert.Equal(cachedResponse, result);

        _telemetryRepositoryMock.Verify(
            repository => repository.GetLatestAsync(
                It.IsAny<Guid>(),
                It.IsAny<MetricType>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task GetLatestAsync_ShouldQueryDatabaseAndPopulateCache_WhenCacheMiss()
    {
        var telemetry = CreateTelemetry();

        var cacheKey = GetCacheKey();

        _cacheServiceMock
            .Setup(cache => cache.GetAsync<TelemetryResponse>(
                cacheKey,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((TelemetryResponse?)null);

        _telemetryRepositoryMock
            .Setup(repository => repository.GetLatestAsync(
                _device.Id,
                MetricType.Temperature,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(telemetry);

        var result = await _service.GetLatestAsync(
            _device.Id,
            MetricType.Temperature);

        Assert.NotNull(result);

        Assert.Equal(telemetry.Id, result.Id);

        _cacheServiceMock.Verify(
            cache => cache.SetAsync(
                cacheKey,
                It.Is<TelemetryResponse>(
                    response => response.Id == telemetry.Id),
                TimeSpan.FromSeconds(30),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task GetLatestAsync_ShouldNotPopulateCache_WhenTelemetryDoesNotExist()
    {
        var cacheKey = GetCacheKey();

        _cacheServiceMock
            .Setup(cache => cache.GetAsync<TelemetryResponse>(
                cacheKey,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((TelemetryResponse?)null);

        _telemetryRepositoryMock
            .Setup(repository => repository.GetLatestAsync(
                _device.Id,
                MetricType.Temperature,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Telemetry?)null);

        var result = await _service.GetLatestAsync(
            _device.Id,
            MetricType.Temperature);

        Assert.Null(result);

        _cacheServiceMock.Verify(
            cache => cache.SetAsync(
                It.IsAny<string>(),
                It.IsAny<TelemetryResponse>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task RecordAsync_ShouldInvalidateLatestTelemetryCache()
    {
        var request = new RecordTelemetryRequest(
            _device.Id,
            MetricType.Temperature,
            65,
            DateTime.UtcNow);

        await _service.RecordAsync(request);

        _cacheServiceMock.Verify(
            cache => cache.RemoveAsync(
                GetCacheKey(),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task RecordAsync_ShouldNotInvalidateCache_WhenPersistenceFails()
    {
        _unitOfWorkMock
            .Setup(unitOfWork =>
                unitOfWork.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new InvalidOperationException(
                    "Database write failed."));

        var request = new RecordTelemetryRequest(
            _device.Id,
            MetricType.Temperature,
            65,
            DateTime.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RecordAsync(request));

        _cacheServiceMock.Verify(
            cache => cache.RemoveAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }

    private Telemetry CreateTelemetry()
    {
        return new Telemetry(
            _device.Id,
            MetricType.Temperature,
            65.5,
            DateTime.UtcNow);
    }

    private string GetCacheKey()
    {
        return CacheKeys.LatestTelemetry(
            _device.Id,
            MetricType.Temperature);
    }
}
