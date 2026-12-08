using Microsoft.EntityFrameworkCore;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Npgsql;
using Xunit;

namespace NexusOps.IntegrationTests.Persistence;

public class UnitOfWorkTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public UnitOfWorkTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldPersistMultipleRepositoryChanges()
    {
        // Arrange
        var device = CreateDevice();

        var telemetry = new Telemetry(
            device.Id,
            MetricType.Temperature,
            25.5,
            DateTime.UtcNow);

        var alert = new Alert(
            device.Id,
            "Temperature threshold exceeded",
            AlertSeverity.Warning);

        // Act
        await using (var context = _fixture.CreateDbContext())
        {
            var deviceRepository =
                new DeviceRepository(context);

            var telemetryRepository =
                new TelemetryRepository(context);

            var alertRepository =
                new AlertRepository(context);

            var unitOfWork = new UnitOfWork(context);

            await deviceRepository.AddAsync(device);
            await telemetryRepository.AddAsync(telemetry);
            await alertRepository.AddAsync(alert);

            await unitOfWork.SaveChangesAsync();
        }

        // Assert
        await using var verificationContext =
            _fixture.CreateDbContext();

        var savedDevice = await new DeviceRepository(
            verificationContext).GetByIdAsync(device.Id);

        var savedTelemetry = await new TelemetryRepository(
            verificationContext).GetByIdAsync(telemetry.Id);

        var savedAlert = await new AlertRepository(
            verificationContext).GetByIdAsync(alert.Id);

        Assert.NotNull(savedDevice);
        Assert.NotNull(savedTelemetry);
        Assert.NotNull(savedAlert);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenOperationFails_ShouldRollbackAllChanges()
    {
        var device = CreateDevice();

        // This device does not exist.
        var invalidTelemetry = new Telemetry(
            Guid.NewGuid(),
            MetricType.Temperature,
            25.5,
            DateTime.UtcNow);

        await using (var context = _fixture.CreateDbContext())
        {
            var deviceRepository =
                new DeviceRepository(context);

            var telemetryRepository =
                new TelemetryRepository(context);

            var unitOfWork = new UnitOfWork(context);

            await deviceRepository.AddAsync(device);

            await telemetryRepository.AddAsync(
                invalidTelemetry);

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
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var savedDevice = await new DeviceRepository(
            verificationContext).GetByIdAsync(device.Id);

        var savedTelemetry = await new TelemetryRepository(
            verificationContext).GetByIdAsync(
                invalidTelemetry.Id);

        Assert.Null(savedDevice);
        Assert.Null(savedTelemetry);
    }

    [Fact]
    public async Task Transaction_WhenRolledBack_ShouldNotPersistChanges()
    {
        var device = CreateDevice();

        await using (var context = _fixture.CreateDbContext())
        {
            await using var transaction =
                await context.Database.BeginTransactionAsync();

            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            await repository.AddAsync(device);
            await unitOfWork.SaveChangesAsync();

            // Verify inside the transaction.
            Assert.True(
                await repository.ExistsAsync(device.Id));

            await transaction.RollbackAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var repositoryAfterRollback =
            new DeviceRepository(verificationContext);

        var result = await repositoryAfterRollback
            .GetByIdAsync(device.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task Transaction_WhenCommitted_ShouldPersistChanges()
    {
        var device = CreateDevice();

        await using (var context = _fixture.CreateDbContext())
        {
            await using var transaction =
                await context.Database.BeginTransactionAsync();

            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            await repository.AddAsync(device);
            await unitOfWork.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var repositoryAfterCommit =
            new DeviceRepository(verificationContext);

        var result = await repositoryAfterCommit
            .GetByIdAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal(device.Id, result.Id);
        Assert.Equal(device.Name, result.Name);
    }

    private static Device CreateDevice()
    {
        return new Device(
            $"Sensor-{Guid.NewGuid():N}",
            DeviceType.TemperatureSensor,
            "Ankara");
    }
}
