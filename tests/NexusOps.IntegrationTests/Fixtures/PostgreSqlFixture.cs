using Microsoft.EntityFrameworkCore;
using NexusOps.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace NexusOps.IntegrationTests.Fixtures;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:17")
            .WithDatabase("nexusops_test")
            .WithUsername("postgres")
            .WithPassword("test_password")
            .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateDbContext();

        await context.Database.MigrateAsync();
    }

    public NexusOpsDbContext CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<NexusOpsDbContext>()
                .UseNpgsql(_container.GetConnectionString())
                .Options;

        return new NexusOpsDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
