using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusOps.Infrastructure.Messaging;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;
using Xunit;

namespace NexusOps.IntegrationTests.Fixtures;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    private const string UserName = "nexusops_test";

    private const string Password = "nexusops_test_password";

    private readonly RabbitMqContainer _container =
        new RabbitMqBuilder("rabbitmq:4-management")
            .WithUsername(UserName)
            .WithPassword(Password)
            .Build();

    public RabbitMqEventPublisher Publisher
    {
        get;
        private set;
    } = null!;

    public IConnection Connection
    {
        get;
        private set;
    } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var connectionFactory = new ConnectionFactory
        {
            Uri = new Uri(
                _container.GetConnectionString())
        };

        Connection =
            await connectionFactory.CreateConnectionAsync();

        var options = Options.Create(
            new RabbitMqOptions
            {
                Enabled = true,

                HostName = _container.Hostname,

                Port = _container.GetMappedPublicPort(5672),

                UserName = UserName,

                Password = Password,

                VirtualHost = "/",

                PublishTimeoutSeconds = 10
            });

        Publisher = new RabbitMqEventPublisher(
            options,
            NullLogger<RabbitMqEventPublisher>.Instance);

        await using var channel =
            await Connection.CreateChannelAsync();

        await RabbitMqTopology.DeclareAsync(channel);
    }

    public async Task DisposeAsync()
    {
        if (Publisher is not null)
        {
            await Publisher.DisposeAsync();
        }

        if (Connection is not null)
        {
            await Connection.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
