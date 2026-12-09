using System.Text.Json;
using NexusOps.Application.Messaging;
using NexusOps.Application.Notifications;
using NexusOps.Infrastructure.Messaging;
using NexusOps.IntegrationTests.Fixtures;
using RabbitMQ.Client;
using Xunit;

namespace NexusOps.IntegrationTests.Messaging;

public sealed class RabbitMqMessagingTests
    : IClassFixture<RabbitMqFixture>
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly RabbitMqFixture _fixture;

    public RabbitMqMessagingTests(
        RabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData(
        RealtimeEvents.TelemetryReceived,
        RabbitMqTopology.TelemetryQueue,
        "telemetry.received")]
    [InlineData(
        RealtimeEvents.AlertCreated,
        RabbitMqTopology.AlertQueue,
        "alert.created")]
    [InlineData(
        RealtimeEvents.DeviceStatusChanged,
        RabbitMqTopology.DeviceQueue,
        "device.status.changed")]
    public async Task PublishAsync_ShouldRouteEventToCorrectQueue(
        string eventType,
        string queue,
        string routingKey)
    {
        await using var channel =
            await _fixture.Connection.CreateChannelAsync();

        var integrationEvent = IntegrationEvent.Create(
            eventType,
            new
            {
                DeviceId = Guid.NewGuid(),
                Value = 72.5
            });

        await _fixture.Publisher.PublishAsync(
            integrationEvent);

        var message = await ReceiveMessageAsync(
            channel,
            queue);

        var receivedEvent =
            JsonSerializer.Deserialize<IntegrationEvent>(
                message.Body.Span,
                JsonOptions);

        Assert.NotNull(receivedEvent);

        Assert.Equal(
            integrationEvent.EventId,
            receivedEvent.EventId);

        Assert.Equal(
            eventType,
            receivedEvent.EventType);

        Assert.Equal(
            routingKey,
            message.RoutingKey);

        Assert.Equal(
            integrationEvent.EventId.ToString(),
            message.BasicProperties.MessageId);

        Assert.Equal(
            "application/json",
            message.BasicProperties.ContentType);

        Assert.True(
            message.BasicProperties.Persistent);

        Assert.Equal(
            1,
            receivedEvent.Version);

        Assert.Equal(
            72.5,
            receivedEvent.Payload
                .GetProperty("value")
                .GetDouble());

        await channel.BasicAckAsync(
            deliveryTag: message.DeliveryTag,
            multiple: false);
    }

    [Fact]
    public async Task BasicAck_ShouldRemoveMessageFromQueue()
    {
        await using var channel =
            await _fixture.Connection.CreateChannelAsync();

        var integrationEvent = IntegrationEvent.Create(
            RealtimeEvents.TelemetryReceived,
            new
            {
                DeviceId = Guid.NewGuid(),
                Value = 55.5
            });

        await _fixture.Publisher.PublishAsync(
            integrationEvent);

        var message = await ReceiveMessageAsync(
            channel,
            RabbitMqTopology.TelemetryQueue);

        await channel.BasicAckAsync(
            deliveryTag: message.DeliveryTag,
            multiple: false);

        var queueState =
            await channel.QueueDeclarePassiveAsync(
                RabbitMqTopology.TelemetryQueue);

        Assert.Equal(
            0u,
            queueState.MessageCount);

        await channel.CloseAsync();

        await using var verificationChannel =
            await _fixture.Connection.CreateChannelAsync();

        var remainingMessage =
            await verificationChannel.BasicGetAsync(
                queue: RabbitMqTopology.TelemetryQueue,
                autoAck: true);

        Assert.Null(remainingMessage);
    }

    [Fact]
    public async Task BasicNack_ShouldRouteMessageToDeadLetterQueue()
    {
        await using var channel =
            await _fixture.Connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true));

        var body = JsonSerializer.SerializeToUtf8Bytes(
            new { invalid = true });

        var messageId = Guid.NewGuid().ToString();

        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.Exchange,
            routingKey: "telemetry.received",
            mandatory: true,
            basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                MessageId = messageId,
                Persistent = true
            },
            body: body);

        var originalMessage =
            await ReceiveMessageAsync(
                channel,
                RabbitMqTopology.TelemetryQueue);

        Assert.Equal(
            messageId,
            originalMessage.BasicProperties.MessageId);

        await channel.BasicNackAsync(
            deliveryTag: originalMessage.DeliveryTag,
            multiple: false,
            requeue: false);

        var deadLetterMessage =
            await ReceiveMessageAsync(
                channel,
                RabbitMqTopology.DeadLetterQueue);

        Assert.Equal(
            RabbitMqTopology.DeadLetterExchange,
            deadLetterMessage.Exchange);

        Assert.Equal(
            "telemetry.received",
            deadLetterMessage.RoutingKey);

        Assert.Equal(
            messageId,
            deadLetterMessage.BasicProperties.MessageId);

        Assert.Equal(
            body,
            deadLetterMessage.Body.ToArray());

        Assert.NotNull(
            deadLetterMessage.BasicProperties.Headers);

        Assert.True(
            deadLetterMessage.BasicProperties.Headers!
                .ContainsKey("x-death"));

        await channel.BasicAckAsync(
            deliveryTag: deadLetterMessage.DeliveryTag,
            multiple: false);

        var queueState =
            await channel.QueueDeclarePassiveAsync(
                RabbitMqTopology.TelemetryQueue);

        Assert.Equal(
            0u,
            queueState.MessageCount);
    }

    private static async Task<BasicGetResult>
        ReceiveMessageAsync(
            IChannel channel,
            string queue)
    {
        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10));

        while (!timeout.IsCancellationRequested)
        {
            var message =
                await channel.BasicGetAsync(
                    queue: queue,
                    autoAck: false,
                    cancellationToken: timeout.Token);

            if (message is not null)
            {
                return message;
            }

            await Task.Delay(
                TimeSpan.FromMilliseconds(100),
                timeout.Token);
        }

        throw new TimeoutException(
            $"No message received from queue '{queue}'.");
    }
}
