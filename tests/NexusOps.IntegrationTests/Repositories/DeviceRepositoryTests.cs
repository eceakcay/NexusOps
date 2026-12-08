using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Repositories;

public class DeviceRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public DeviceRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistDevice()
    {
        // Arrange
        var device = CreateDevice();

        // Act
        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            await repository.AddAsync(device);
            await unitOfWork.SaveChangesAsync();
        }

        // Assert
        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new DeviceRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal(device.Id, result.Id);
        Assert.Equal(device.Name, result.Name);
        Assert.Equal(device.Type, result.Type);
        Assert.Equal(device.Location, result.Location);
        Assert.Equal(DeviceStatus.Offline, result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_WhenDeviceDoesNotExist_ShouldReturnNull()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);

        var result = await repository.GetByIdAsync(
            Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task ExistsAsync_WhenDeviceExists_ShouldReturnTrue()
    {
        var device = CreateDevice();

        await SeedDeviceAsync(device);

        await using var context =
            _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);

        var exists = await repository.ExistsAsync(device.Id);

        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsAsync_WhenDeviceDoesNotExist_ShouldReturnFalse()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);

        var exists = await repository.ExistsAsync(
            Guid.NewGuid());

        Assert.False(exists);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPersistedDevices()
    {
        var firstDevice = CreateDevice();
        var secondDevice = CreateDevice();

        await SeedDeviceAsync(firstDevice);
        await SeedDeviceAsync(secondDevice);

        await using var context =
            _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);

        var result = await repository.GetAllAsync();

        Assert.Contains(result, d => d.Id == firstDevice.Id);
        Assert.Contains(result, d => d.Id == secondDevice.Id);
    }

    [Fact]
    public async Task Update_ShouldPersistDeviceChanges()
    {
        var device = CreateDevice();

        await SeedDeviceAsync(device);

        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingDevice =
                await repository.GetByIdAsync(device.Id);

            Assert.NotNull(existingDevice);

            existingDevice.UpdateDetails(
                "Updated Sensor",
                "Istanbul");

            repository.Update(existingDevice);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new DeviceRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal("Updated Sensor", result.Name);
        Assert.Equal("Istanbul", result.Location);
        Assert.NotNull(result.UpdatedAt);
    }

    [Fact]
    public async Task Delete_ShouldRemoveDevice()
    {
        var device = CreateDevice();

        await SeedDeviceAsync(device);

        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingDevice =
                await repository.GetByIdAsync(device.Id);

            Assert.NotNull(existingDevice);

            repository.Delete(existingDevice);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new DeviceRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(device.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task RecordHeartbeat_ShouldPersistDeviceStatus()
    {
        var device = CreateDevice();

        await SeedDeviceAsync(device);

        await using (var context = _fixture.CreateDbContext())
        {
            var repository = new DeviceRepository(context);
            var unitOfWork = new UnitOfWork(context);

            var existingDevice =
                await repository.GetByIdAsync(device.Id);

            Assert.NotNull(existingDevice);

            existingDevice.RecordHeartbeat();

            repository.Update(existingDevice);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new DeviceRepository(verificationContext);

        var result = await verificationRepository
            .GetByIdAsync(device.Id);

        Assert.NotNull(result);
        Assert.Equal(DeviceStatus.Online, result.Status);
        Assert.NotNull(result.LastSeenAt);
    }

    private async Task SeedDeviceAsync(Device device)
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository = new DeviceRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await repository.AddAsync(device);
        await unitOfWork.SaveChangesAsync();
    }

    private static Device CreateDevice()
    {
        return new Device(
            $"Sensor-{Guid.NewGuid():N}",
            DeviceType.TemperatureSensor,
            "Ankara");
    }
}
