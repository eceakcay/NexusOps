using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Services;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Services;

public sealed class DeviceOfflineMonitorTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public DeviceOfflineMonitorTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldMarkExpiredDeviceOffline()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            DateTime.UtcNow.AddMinutes(-5));

        await RunMonitorAsync();

        await using var context =
            _fixture.CreateDbContext();

        var device = await context.Devices
            .SingleAsync(d => d.Id == deviceId);

        Assert.Equal(
            DeviceStatus.Offline,
            device.Status);

        Assert.NotNull(device.UpdatedAt);

        var alerts = await context.Alerts
            .Where(a => a.DeviceId == deviceId)
            .ToListAsync();

        var alert = Assert.Single(alerts);

        Assert.Equal(
            AlertSeverity.Warning,
            alert.Severity);

        Assert.Equal(
            AlertStatus.Open,
            alert.Status);

        Assert.Contains(
            "[AUTO:DEVICE_OFFLINE]",
            alert.Message);
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldKeepRecentlySeenDeviceOnline()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            DateTime.UtcNow);

        await RunMonitorAsync();

        await using var context =
            _fixture.CreateDbContext();

        var device = await context.Devices
            .SingleAsync(d => d.Id == deviceId);

        Assert.Equal(
            DeviceStatus.Online,
            device.Status);

        Assert.False(
            await context.Alerts.AnyAsync(
                a => a.DeviceId == deviceId));
    }

    [Theory]
    [InlineData(DeviceStatus.Maintenance)]
    [InlineData(DeviceStatus.Error)]
    [InlineData(DeviceStatus.Offline)]
    public async Task MarkOfflineDevicesAsync_ShouldNotChangeNonOnlineDevices(
        DeviceStatus status)
    {
        var deviceId = await SeedDeviceAsync(
            status,
            DateTime.UtcNow.AddMinutes(-5));

        await RunMonitorAsync();

        await using var context =
            _fixture.CreateDbContext();

        var device = await context.Devices
            .SingleAsync(d => d.Id == deviceId);

        Assert.Equal(status, device.Status);

        Assert.False(
            await context.Alerts.AnyAsync(
                a => a.DeviceId == deviceId));
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldIgnoreDeviceWithoutHeartbeat()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            null);

        await RunMonitorAsync();

        await using var context =
            _fixture.CreateDbContext();

        var device = await context.Devices
            .SingleAsync(d => d.Id == deviceId);

        Assert.Equal(
            DeviceStatus.Online,
            device.Status);

        Assert.Null(device.LastSeenAt);

        Assert.False(
            await context.Alerts.AnyAsync(
                a => a.DeviceId == deviceId));
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldNotCreateDuplicateAlerts()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            DateTime.UtcNow.AddMinutes(-5));

        await RunMonitorAsync();

        await RunMonitorAsync();

        await using var context =
            _fixture.CreateDbContext();

        var alerts = await context.Alerts
            .Where(a => a.DeviceId == deviceId)
            .ToListAsync();

        Assert.Single(alerts);
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldAllowHeartbeatRecovery()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            DateTime.UtcNow.AddMinutes(-5));

        await RunMonitorAsync();

        await using (var context =
            _fixture.CreateDbContext())
        {
            var device = await context.Devices
                .SingleAsync(d => d.Id == deviceId);

            Assert.Equal(
                DeviceStatus.Offline,
                device.Status);

            device.RecordHeartbeat();

            await context.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var recoveredDevice =
            await verificationContext.Devices
                .SingleAsync(d => d.Id == deviceId);

        Assert.Equal(
            DeviceStatus.Online,
            recoveredDevice.Status);

        Assert.NotNull(
            recoveredDevice.LastSeenAt);

        Assert.True(
            recoveredDevice.LastSeenAt.Value >
                DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task MarkOfflineDevicesAsync_ShouldReuseActiveAlertAfterSecondDisconnect()
    {
        var deviceId = await SeedDeviceAsync(
            DeviceStatus.Online,
            DateTime.UtcNow.AddMinutes(-5));

        await RunMonitorAsync();

        await using (var context =
            _fixture.CreateDbContext())
        {
            var device = await context.Devices
                .SingleAsync(d => d.Id == deviceId);

            device.RecordHeartbeat();

            await context.SaveChangesAsync();

            await context.Devices
                .Where(d => d.Id == deviceId)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        d => d.LastSeenAt,
                        (DateTime?)DateTime.UtcNow
                            .AddMinutes(-5)));
        }

        await RunMonitorAsync();

        await using var verificationContext =
            _fixture.CreateDbContext();

        var alerts = await verificationContext.Alerts
            .Where(a => a.DeviceId == deviceId)
            .ToListAsync();

        Assert.Single(alerts);
    }

    private async Task RunMonitorAsync()
    {
        await using var context =
            _fixture.CreateDbContext();

        var monitor = new DeviceOfflineMonitor(
            context);

        await monitor.MarkOfflineDevicesAsync(
            DateTime.UtcNow.AddSeconds(-60));
    }

    private async Task<Guid> SeedDeviceAsync(
        DeviceStatus status,
        DateTime? lastSeenAt)
    {
        var device = new Device(
            $"Monitor-Test-{Guid.NewGuid():N}",
            DeviceType.TemperatureSensor,
            "Integration Test Factory");

        device.ChangeStatus(status);

        await using var context =
            _fixture.CreateDbContext();

        await context.Devices.AddAsync(device);

        await context.SaveChangesAsync();

        await context.Devices
            .Where(d => d.Id == device.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    d => d.LastSeenAt,
                    lastSeenAt));

        return device.Id;
    }
}
