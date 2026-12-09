using RabbitMQ.Client;

namespace NexusOps.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string Exchange =
        "nexusops.events";

    public const string DeadLetterExchange =
        "nexusops.dlx";

    public const string TelemetryQueue =
        "nexusops.telemetry";

    public const string AlertQueue =
        "nexusops.alerts";

    public const string DeviceQueue =
        "nexusops.devices";

    public const string DeadLetterQueue =
        "nexusops.dead-letter";

    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: DeadLetterExchange,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: DeadLetterQueue,
            exchange: DeadLetterExchange,
            routingKey: string.Empty,
            cancellationToken: cancellationToken);

        await DeclareQueueAsync(
            channel,
            TelemetryQueue,
            "telemetry.#",
            cancellationToken);

        await DeclareQueueAsync(
            channel,
            AlertQueue,
            "alert.#",
            cancellationToken);

        await DeclareQueueAsync(
            channel,
            DeviceQueue,
            "device.#",
            cancellationToken);
    }

    private static async Task DeclareQueueAsync(
        IChannel channel,
        string queue,
        string routingKey,
        CancellationToken cancellationToken)
    {
        var arguments =
            new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] =
                    DeadLetterExchange
            };

        await channel.QueueDeclareAsync(
            queue: queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: queue,
            exchange: Exchange,
            routingKey: routingKey,
            cancellationToken: cancellationToken);
    }
}
