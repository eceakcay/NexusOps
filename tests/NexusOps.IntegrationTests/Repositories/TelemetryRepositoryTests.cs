using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Repositories;

public class TelemetryRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public TelemetryRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistTelemetry()
    {
        // Arrange
        var device = await CreateDeviceAsync();

        var telemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            24.5,
            DateTime.UtcNow);

        // Act
        await SeedTelemetryAsync(telemetry);

        // Assert
        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByIdAsync(telemetry.Id);

        Assert.NotNull(result);
        Assert.Equal(telemetry.Id, result.Id);
        Assert.Equal(device.Id, result.DeviceId);
        Assert.Equal(MetricType.Temperature, result.MetricType);
        Assert.Equal(24.5, result.Value);
    }

    [Fact]
    public async Task GetByIdAsync_WhenTelemetryDoesNotExist_ShouldReturnNull()
    {
        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByDeviceIdAsync_ShouldReturnOnlyDeviceTelemetry()
    {
        var firstDevice = await CreateDeviceAsync();
        var secondDevice = await CreateDeviceAsync();

        var firstTelemetry = new Telemetry(
            firstDevice.Id,
            MetricType.Temperature,
            24.5,
            DateTime.UtcNow);

        var secondTelemetry = new Telemetry(
            secondDevice.Id,
            MetricType.Temperature,
            30.5,
            DateTime.UtcNow);

        await SeedTelemetryAsync(firstTelemetry, secondTelemetry);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDeviceIdAsync(firstDevice.Id);

        Assert.Single(result);
        Assert.Equal(firstTelemetry.Id, result[0].Id);
        Assert.All(result, t => Assert.Equal(firstDevice.Id, t.DeviceId));
    }

    [Fact]
    public async Task GetByDeviceIdAsync_WhenNoTelemetryExists_ShouldReturnEmpty()
    {
        var device = await CreateDeviceAsync();

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDeviceIdAsync(device.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByDeviceIdAsync_ShouldReturnNewestRecordsFirst()
    {
        var device = await CreateDeviceAsync();
        var now = DateTime.UtcNow;

        var olderTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            21.5,
            now.AddMinutes(-10));

        var newerTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            25.5,
            now);

        await SeedTelemetryAsync(olderTelemetry, newerTelemetry);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDeviceIdAsync(device.Id);

        Assert.Equal(2, result.Count);
        Assert.Equal(newerTelemetry.Id, result[0].Id);
        Assert.Equal(olderTelemetry.Id, result[1].Id);
    }

    [Fact]
    public async Task GetLatestAsync_ShouldReturnMostRecentTelemetry()
    {
        var device = await CreateDeviceAsync();
        var now = DateTime.UtcNow;

        var olderTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            20,
            now.AddMinutes(-10));

        var latestTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            28,
            now);

        await SeedTelemetryAsync(olderTelemetry, latestTelemetry);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetLatestAsync(
            device.Id,
            MetricType.Temperature);

        Assert.NotNull(result);
        Assert.Equal(latestTelemetry.Id, result.Id);
        Assert.Equal(28, result.Value);
    }

    [Fact]
    public async Task GetLatestAsync_ShouldFilterByMetricType()
    {
        var device = await CreateDeviceAsync();
        var now = DateTime.UtcNow;

        var temperatureTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            24.5,
            now.AddMinutes(-5));

        var humidityTelemetry = new Telemetry(
            device.Id,
            MetricType.Humidity,
            65,
            now);

        await SeedTelemetryAsync(
            temperatureTelemetry,
            humidityTelemetry);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetLatestAsync(
            device.Id,
            MetricType.Temperature);

        Assert.NotNull(result);
        Assert.Equal(temperatureTelemetry.Id, result.Id);
        Assert.Equal(MetricType.Temperature, result.MetricType);
    }

    [Fact]
    public async Task GetLatestAsync_WhenTelemetryDoesNotExist_ShouldReturnNull()
    {
        var device = await CreateDeviceAsync();

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetLatestAsync(
            device.Id,
            MetricType.Temperature);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByDateRangeAsync_ShouldReturnRecordsWithinRange()
    {
        var device = await CreateDeviceAsync();

        var startDate = new DateTime(
            2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        var endDate = startDate.AddHours(2);

        var beforeRange = new Telemetry(
            device.Id,
            MetricType.Temperature,
            20,
            startDate.AddMinutes(-30));

        var withinRange = new Telemetry(
            device.Id,
            MetricType.Temperature,
            25,
            startDate.AddHours(1));

        var afterRange = new Telemetry(
            device.Id,
            MetricType.Temperature,
            30,
            endDate.AddMinutes(30));

        await SeedTelemetryAsync(
            beforeRange,
            withinRange,
            afterRange);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDateRangeAsync(
            device.Id,
            startDate,
            endDate);

        Assert.Single(result);
        Assert.Equal(withinRange.Id, result[0].Id);
    }

    [Fact]
    public async Task GetByDateRangeAsync_ShouldIncludeBoundaryDates()
    {
        var device = await CreateDeviceAsync();

        var startDate = new DateTime(
            2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        var endDate = startDate.AddHours(2);

        var startTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            22,
            startDate);

        var endTelemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            26,
            endDate);

        await SeedTelemetryAsync(endTelemetry, startTelemetry);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDateRangeAsync(
            device.Id,
            startDate,
            endDate);

        Assert.Equal(2, result.Count);
        Assert.Equal(startTelemetry.Id, result[0].Id);
        Assert.Equal(endTelemetry.Id, result[1].Id);
    }

    [Fact]
    public async Task GetByDateRangeAsync_WhenNoRecordsExist_ShouldReturnEmpty()
    {
        var device = await CreateDeviceAsync();

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);

        var result = await repository.GetByDateRangeAsync(
            device.Id,
            DateTime.UtcNow.AddHours(-1),
            DateTime.UtcNow);

        Assert.Empty(result);
    }

    [Fact]
    public async Task AddAsync_WhenDeviceDoesNotExist_ShouldThrowDbUpdateException()
    {
        var telemetry = new Telemetry(
            Guid.NewGuid(),
            MetricType.Temperature,
            24.5,
            DateTime.UtcNow);

        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await repository.AddAsync(telemetry);

        await Assert.ThrowsAsync<DbUpdateException>(
            async () => await unitOfWork.SaveChangesAsync());
    }

    private async Task<Device> CreateDeviceAsync()
    {
        var device = new Device(
            $"Sensor-{Guid.NewGuid():N}",
            DeviceType.TemperatureSensor,
            "Ankara");

        await using var context = _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await repository.AddAsync(device);
        await unitOfWork.SaveChangesAsync();

        return device;
    }

    private async Task SeedTelemetryAsync(
        params Telemetry[] telemetryRecords)
    {
        await using var context = _fixture.CreateDbContext();

        var repository = new TelemetryRepository(context);
        var unitOfWork = new UnitOfWork(context);

        foreach (var telemetry in telemetryRecords)
        {
            await repository.AddAsync(telemetry);
        }

        await unitOfWork.SaveChangesAsync();
    }
}
