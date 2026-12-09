using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NexusOps.Application.Interfaces.Messaging;
using NexusOps.Application.Messaging;
using RabbitMQ.Client;

namespace NexusOps.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher
    : IEventPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;

    private readonly ILogger<RabbitMqEventPublisher> _logger;

    private readonly SemaphoreSlim _gate = new(1, 1);

    private IConnection? _connection;

    private IChannel? _channel;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        using var timeoutSource =
            CancellationTokenSource
                .CreateLinkedTokenSource(
                    cancellationToken);

        timeoutSource.CancelAfter(
            TimeSpan.FromSeconds(
                _options.PublishTimeoutSeconds));

        var token = timeoutSource.Token;

        await _gate.WaitAsync(token);

        try
        {
            await EnsureChannelAsync(token);

            var routingKey =
                EventRoutingKeys.GetRoutingKey(
                    integrationEvent.EventType);

            var body =
                JsonSerializer.SerializeToUtf8Bytes(
                    integrationEvent,
                    JsonOptions);

            var properties = new BasicProperties
            {
                ContentType = "application/json",

                MessageId =
                    integrationEvent.EventId.ToString(),

                Type = integrationEvent.EventType,

                Persistent = true
            };

            await _channel!.BasicPublishAsync(
                exchange: RabbitMqTopology.Exchange,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: token);

            _logger.LogInformation(
                "RabbitMQ event published: {EventType}, " +
                "RoutingKey: {RoutingKey}, EventId: {EventId}",
                integrationEvent.EventType,
                routingKey,
                integrationEvent.EventId);
        }
        catch
        {
            await ResetConnectionAsync();

            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureChannelAsync(
        CancellationToken cancellationToken)
    {
        if (_connection?.IsOpen == true &&
            _channel?.IsOpen == true)
        {
            return;
        }

        await ResetConnectionAsync();

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,

            Port = _options.Port,

            UserName = _options.UserName,

            Password = _options.Password,

            VirtualHost = _options.VirtualHost,

            AutomaticRecoveryEnabled = false,

            RequestedConnectionTimeout =
                TimeSpan.FromSeconds(5)
        };

        _connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        _channel =
            await _connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken);

        await RabbitMqTopology.DeclareAsync(
            _channel,
            cancellationToken);

        _logger.LogInformation(
            "RabbitMQ publisher connected.");
    }

    private async Task ResetConnectionAsync()
    {
        var channel = _channel;
        var connection = _connection;

        _channel = null;
        _connection = null;

        if (channel is not null)
        {
            try
            {
                await channel.DisposeAsync();
            }
            catch (Exception exception)
            {
                _logger.LogDebug(
                    exception,
                    "RabbitMQ channel disposal failed.");
            }
        }

        if (connection is not null)
        {
            try
            {
                await connection.DisposeAsync();
            }
            catch (Exception exception)
            {
                _logger.LogDebug(
                    exception,
                    "RabbitMQ connection disposal failed.");
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();

        try
        {
            await ResetConnectionAsync();
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }
}
