using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusOps.Infrastructure.Caching;
using Testcontainers.Redis;
using Xunit;

namespace NexusOps.IntegrationTests.Fixtures;

public sealed class RedisFixture : IAsyncLifetime
{
    private readonly RedisContainer _container =
        new RedisBuilder("redis:7.4-alpine")
            .Build();

    private RedisCache? _cache;

    public RedisCacheService Service { get; private set; }
        = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = Options.Create(
            new RedisCacheOptions
            {
                Configuration =
                    _container.GetConnectionString(),

                InstanceName = "nexusops-test:"
            });

        _cache = new RedisCache(options);

        Service = new RedisCacheService(
            _cache,
            NullLogger<RedisCacheService>.Instance);
    }

    public async Task DisposeAsync()
    {
        _cache?.Dispose();

        await _container.DisposeAsync();
    }
}
