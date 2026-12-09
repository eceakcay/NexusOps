using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Domain.Enums;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Caching;

public sealed class RedisCacheServiceTests
    : IClassFixture<RedisFixture>
{
    private readonly RedisFixture _fixture;

    public RedisCacheServiceTests(
        RedisFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SetAndGetAsync_ShouldReturnStoredValue()
    {
        var key = CreateKey();

        var telemetry = CreateTelemetry();

        await _fixture.Service.SetAsync(
            key,
            telemetry,
            TimeSpan.FromMinutes(1));

        var result =
            await _fixture.Service.GetAsync<TelemetryResponse>(
                key);

        Assert.Equal(telemetry, result);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNull_WhenKeyDoesNotExist()
    {
        var result =
            await _fixture.Service.GetAsync<TelemetryResponse>(
                CreateKey());

        Assert.Null(result);
    }

    [Fact]
    public async Task RemoveAsync_ShouldDeleteCachedValue()
    {
        var key = CreateKey();

        await _fixture.Service.SetAsync(
            key,
            CreateTelemetry(),
            TimeSpan.FromMinutes(1));

        await _fixture.Service.RemoveAsync(key);

        var result =
            await _fixture.Service.GetAsync<TelemetryResponse>(
                key);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNull_AfterExpiration()
    {
        var key = CreateKey();

        await _fixture.Service.SetAsync(
            key,
            CreateTelemetry(),
            TimeSpan.FromSeconds(1));

        await Task.Delay(
            TimeSpan.FromSeconds(2));

        var result =
            await _fixture.Service.GetAsync<TelemetryResponse>(
                key);

        Assert.Null(result);
    }

    private static string CreateKey()
    {
        return $"test:{Guid.NewGuid():N}";
    }

    private static TelemetryResponse CreateTelemetry()
    {
        return new TelemetryResponse(
            Guid.NewGuid(),
            Guid.NewGuid(),
            MetricType.Temperature,
            65.5,
            DateTime.UtcNow,
            DateTime.UtcNow);
    }
}
