using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexusOps.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace NexusOps.IntegrationTests.Fixtures;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:17")
            .WithDatabase("nexusops_api_test")
            .WithUsername("postgres")
            .WithPassword("test_password")
            .Build();

    private NexusOpsApiFactory? _factory;

    public NexusOpsApiFactory Factory =>
    _factory ?? throw new InvalidOperationException(
        "API fixture has not been initialized.");

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _factory = new NexusOpsApiFactory(
            _container.GetConnectionString());

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<NexusOpsDbContext>();

        await context.Database.MigrateAsync();

        Client = _factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing
                .WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
