using System.Text.Json;
using Microsoft.Extensions.Options;
using NexusOps.Application.Messaging;
using NexusOps.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NexusOps.API.BackgroundServices;

public sealed class RabbitMqConsumerService
    : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;

    private readonly ILogger<RabbitMqConsumerService>
        _logger;

    public RabbitMqConsumerService(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumerService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled ||
            !_options.ConsumerEnabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "RabbitMQ consumer connection failed. " +
                    "Retrying in 5 seconds.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "RabbitMQ consumer stopped.");
    }

    private async Task ConsumeAsync(
        CancellationToken cancellationToken)
    {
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

        await using var connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await RabbitMqTopology.DeclareAsync(
            channel,
            cancellationToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 10,
            global: false,
            cancellationToken: cancellationToken);

        await RegisterConsumerAsync(
            channel,
            RabbitMqTopology.TelemetryQueue,
            cancellationToken);

        await RegisterConsumerAsync(
            channel,
            RabbitMqTopology.AlertQueue,
            cancellationToken);

        await RegisterConsumerAsync(
            channel,
            RabbitMqTopology.DeviceQueue,
            cancellationToken);

        _logger.LogInformation(
            "RabbitMQ consumers started. " +
            "Listening to telemetry, alert and device queues.");

        while (connection.IsOpen &&
               channel.IsOpen &&
               !cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(
                TimeSpan.FromSeconds(1),
                cancellationToken);
        }
    }

    private async Task RegisterConsumerAsync(
        IChannel channel,
        string queue,
        CancellationToken cancellationToken)
    {
        var consumer =
            new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, args) =>
        {
            IntegrationEvent? integrationEvent;

            try
            {
                integrationEvent =
                    JsonSerializer
                        .Deserialize<IntegrationEvent>(
                            args.Body.Span,
                            JsonOptions);

                if (integrationEvent is null ||
                    integrationEvent.EventId == Guid.Empty ||
                    integrationEvent.Version != 1 ||
                    integrationEvent.Payload.ValueKind !=
                        JsonValueKind.Object)
                {
                    throw new InvalidOperationException(
                        "Invalid integration event.");
                }

                var expectedRoutingKey =
                    EventRoutingKeys.GetRoutingKey(
                        integrationEvent.EventType);

                if (expectedRoutingKey != args.RoutingKey)
                {
                    throw new InvalidOperationException(
                        "Event routing key does not match.");
                }

                _logger.LogInformation(
                    "RabbitMQ event consumed. " +
                    "Queue: {Queue}, " +
                    "EventType: {EventType}, " +
                    "EventId: {EventId}",
                    queue,
                    integrationEvent.EventType,
                    integrationEvent.EventId);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Invalid RabbitMQ message in {Queue}. " +
                    "Sending to dead-letter exchange.",
                    queue);

                await channel.BasicNackAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    requeue: false);

                return;
            }

            await channel.BasicAckAsync(
                deliveryTag: args.DeliveryTag,
                multiple: false);
        };

        await channel.BasicConsumeAsync(
            queue: queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);
    }
}
