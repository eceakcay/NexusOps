using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Npgsql;
using Xunit;

namespace NexusOps.IntegrationTests.Repositories;

public class AlertRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public AlertRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistAlert()
    {
        // Arrange
        var device = await CreateDeviceAsync();

        var alert = new Alert(
            device.Id,
            "Temperature threshold exceeded",
            AlertSeverity.Warning);

        // Act
        await SeedAlertAsync(alert);

        // Assert
        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByIdAsync(alert.Id);

        Assert.NotNull(result);
        Assert.Equal(alert.Id, result.Id);
        Assert.Equal(device.Id, result.DeviceId);
        Assert.Equal(alert.Message, result.Message);
        Assert.Equal(AlertSeverity.Warning, result.Severity);
        Assert.Equal(AlertStatus.Open, result.Status);
        Assert.Null(result.AcknowledgedAt);
        Assert.Null(result.ResolvedAt);
    }

    [Fact]
    public async Task GetByIdAsync_WhenAlertDoesNotExist_ShouldReturnNull()
    {
        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByDeviceIdAsync_ShouldReturnOnlyDeviceAlerts()
    {
        var firstDevice = await CreateDeviceAsync();
        var secondDevice = await CreateDeviceAsync();

        var firstAlert = new Alert(
            firstDevice.Id,
            "First device warning",
            AlertSeverity.Warning);

        var secondAlert = new Alert(
            secondDevice.Id,
            "Second device error",
            AlertSeverity.Error);

        await SeedAlertAsync(firstAlert, secondAlert);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByDeviceIdAsync(
            firstDevice.Id);

        Assert.Single(result);
        Assert.Equal(firstAlert.Id, result[0].Id);

        Assert.All(
            result,
            a => Assert.Equal(firstDevice.Id, a.DeviceId));
    }

    [Fact]
    public async Task GetByDeviceIdAsync_WhenNoAlertsExist_ShouldReturnEmpty()
    {
        var device = await CreateDeviceAsync();

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByDeviceIdAsync(device.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByStatusAsync_ShouldReturnOpenAlerts()
    {
        var device = await CreateDeviceAsync();

        var openAlert = new Alert(
            device.Id,
            "Open alert",
            AlertSeverity.Warning);

        var acknowledgedAlert = new Alert(
            device.Id,
            "Acknowledged alert",
            AlertSeverity.Error);

        acknowledgedAlert.Acknowledge();

        await SeedAlertAsync(openAlert, acknowledgedAlert);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByStatusAsync(
            AlertStatus.Open);

        Assert.Contains(result, a => a.Id == openAlert.Id);

        Assert.DoesNotContain(
            result,
            a => a.Id == acknowledgedAlert.Id);

        Assert.All(
            result,
            a => Assert.Equal(AlertStatus.Open, a.Status));
    }

    [Fact]
    public async Task GetByStatusAsync_ShouldReturnAcknowledgedAlerts()
    {
        var device = await CreateDeviceAsync();

        var openAlert = new Alert(
            device.Id,
            "Open warning",
            AlertSeverity.Warning);

        var acknowledgedAlert = new Alert(
            device.Id,
            "Acknowledged warning",
            AlertSeverity.Warning);

        acknowledgedAlert.Acknowledge();

        await SeedAlertAsync(openAlert, acknowledgedAlert);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByStatusAsync(
            AlertStatus.Acknowledged);

        Assert.Contains(
            result,
            a => a.Id == acknowledgedAlert.Id);

        Assert.DoesNotContain(
            result,
            a => a.Id == openAlert.Id);

        Assert.All(
            result,
            a => Assert.Equal(
                AlertStatus.Acknowledged,
                a.Status));
    }

    [Fact]
    public async Task GetByStatusAsync_ShouldReturnResolvedAlerts()
    {
        var device = await CreateDeviceAsync();

        var openAlert = new Alert(
            device.Id,
            "Open error",
            AlertSeverity.Error);

        var resolvedAlert = new Alert(
            device.Id,
            "Resolved error",
            AlertSeverity.Error);

        resolvedAlert.Acknowledge();
        resolvedAlert.Resolve();

        await SeedAlertAsync(openAlert, resolvedAlert);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetByStatusAsync(
            AlertStatus.Resolved);

        Assert.Contains(result, a => a.Id == resolvedAlert.Id);

        Assert.DoesNotContain(result, a => a.Id == openAlert.Id);

        Assert.All(
            result,
            a => Assert.Equal(AlertStatus.Resolved, a.Status));
    }

    [Theory]
    [InlineData(AlertSeverity.Info)]
    [InlineData(AlertSeverity.Warning)]
    [InlineData(AlertSeverity.Error)]
    [InlineData(AlertSeverity.Critical)]
    public async Task GetBySeverityAsync_ShouldFilterBySeverity(
        AlertSeverity severity)
    {
        var device = await CreateDeviceAsync();

        var matchingAlert = new Alert(
            device.Id,
            "Matching severity",
            severity);

        var differentSeverity =
            severity == AlertSeverity.Info
                ? AlertSeverity.Critical
                : AlertSeverity.Info;

        var differentAlert = new Alert(
            device.Id,
            "Different severity",
            differentSeverity);

        await SeedAlertAsync(matchingAlert, differentAlert);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);

        var result = await repository.GetBySeverityAsync(
            severity);

        Assert.Contains(result, a => a.Id == matchingAlert.Id);

        Assert.DoesNotContain(
            result,
            a => a.Id == differentAlert.Id);

        Assert.All(
            result,
            a => Assert.Equal(severity, a.Severity));
    }

    [Fact]
    public async Task Update_ShouldPersistAcknowledgedAlert()
    {
        var device = await CreateDeviceAsync();

        var alert = new Alert(
            device.Id,
            "High temperature warning",
            AlertSeverity.Warning);

        await SeedAlertAsync(alert);

        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new AlertRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingAlert =
                await repository.GetByIdAsync(alert.Id);

            Assert.NotNull(existingAlert);

            existingAlert.Acknowledge();

            repository.Update(existingAlert);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new AlertRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(alert.Id);

        Assert.NotNull(result);
        Assert.Equal(AlertStatus.Acknowledged, result.Status);
        Assert.NotNull(result.AcknowledgedAt);
        Assert.NotNull(result.UpdatedAt);
        Assert.Null(result.ResolvedAt);
    }

    [Fact]
    public async Task Update_ShouldPersistResolvedAlert()
    {
        var device = await CreateDeviceAsync();

        var alert = new Alert(
            device.Id,
            "Critical device failure",
            AlertSeverity.Critical);

        alert.Acknowledge();

        await SeedAlertAsync(alert);

        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new AlertRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingAlert =
                await repository.GetByIdAsync(alert.Id);

            Assert.NotNull(existingAlert);

            existingAlert.Resolve();

            repository.Update(existingAlert);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new AlertRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(alert.Id);

        Assert.NotNull(result);
        Assert.Equal(AlertStatus.Resolved, result.Status);
        Assert.NotNull(result.AcknowledgedAt);
        Assert.NotNull(result.ResolvedAt);
        Assert.NotNull(result.UpdatedAt);

        Assert.True(
            result.ResolvedAt.Value >=
            result.AcknowledgedAt.Value);
    }

    [Fact]
    public async Task AddAsync_WhenDeviceDoesNotExist_ShouldThrowForeignKeyViolation()
    {
        var alert = new Alert(
            Guid.NewGuid(),
            "Alert for nonexistent device",
            AlertSeverity.Error);

        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await repository.AddAsync(alert);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            async () => await unitOfWork.SaveChangesAsync());

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgresException.SqlState);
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

    private async Task SeedAlertAsync(params Alert[] alerts)
    {
        await using var context = _fixture.CreateDbContext();

        var repository = new AlertRepository(context);
        var unitOfWork = new UnitOfWork(context);

        foreach (var alert in alerts)
        {
            await repository.AddAsync(alert);
        }

        await unitOfWork.SaveChangesAsync();
    }
}
