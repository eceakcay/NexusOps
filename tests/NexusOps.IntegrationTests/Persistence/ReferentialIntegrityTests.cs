using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Npgsql;
using Xunit;

namespace NexusOps.IntegrationTests.Persistence;

public class ReferentialIntegrityTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public ReferentialIntegrityTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task DeleteDevice_WhenTelemetryExists_ShouldThrowForeignKeyViolation()
    {
        // Arrange
        var device = CreateDevice();

        var telemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            26.5,
            DateTime.UtcNow);

        await using (var context = _fixture.CreateDbContext())
        {
            var deviceRepository =
                new DeviceRepository(context);

            var telemetryRepository =
                new TelemetryRepository(context);

            var unitOfWork = new UnitOfWork(context);

            await deviceRepository.AddAsync(device);
            await telemetryRepository.AddAsync(telemetry);

            await unitOfWork.SaveChangesAsync();
        }

        // Act
        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingDevice =
                await repository.GetByIdAsync(device.Id);

            Assert.NotNull(existingDevice);

            repository.Delete(existingDevice);

            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    async () =>
                        await unitOfWork.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.ForeignKeyViolation,
                postgresException.SqlState);

            Assert.Equal(
                "FK_TelemetryRecords_Devices_DeviceId",
                postgresException.ConstraintName);
        }

        // Assert
        await using var verificationContext =
            _fixture.CreateDbContext();

        var savedDevice = await new DeviceRepository(
            verificationContext).GetByIdAsync(device.Id);

        var savedTelemetry = await new TelemetryRepository(
            verificationContext).GetByIdAsync(telemetry.Id);

        Assert.NotNull(savedDevice);
        Assert.NotNull(savedTelemetry);
    }

    [Fact]
    public async Task DeleteDevice_WhenAlertExists_ShouldThrowForeignKeyViolation()
    {
        // Arrange
        var device = CreateDevice();

        var alert = new Alert(
            device.Id,
            "Critical device failure",
            AlertSeverity.Critical);

        await using (var context = _fixture.CreateDbContext())
        {
            var deviceRepository =
                new DeviceRepository(context);

            var alertRepository =
                new AlertRepository(context);

            var unitOfWork = new UnitOfWork(context);

            await deviceRepository.AddAsync(device);
            await alertRepository.AddAsync(alert);

            await unitOfWork.SaveChangesAsync();
        }

        // Act
        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingDevice =
                await repository.GetByIdAsync(device.Id);

            Assert.NotNull(existingDevice);

            repository.Delete(existingDevice);

            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    async () =>
                        await unitOfWork.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.ForeignKeyViolation,
                postgresException.SqlState);

            Assert.Equal(
                "FK_Alerts_Devices_DeviceId",
                postgresException.ConstraintName);
        }

        // Assert
        await using var verificationContext =
            _fixture.CreateDbContext();

        var savedDevice = await new DeviceRepository(
            verificationContext).GetByIdAsync(device.Id);

        var savedAlert = await new AlertRepository(
            verificationContext).GetByIdAsync(alert.Id);

        Assert.NotNull(savedDevice);
        Assert.NotNull(savedAlert);
    }

    private static Device CreateDevice()
    {
        return new Device(
            $"Sensor-{Guid.NewGuid():N}",
            DeviceType.TemperatureSensor,
            "Ankara");
    }
}
