using NexusOps.Application.Messaging;
using NexusOps.Application.Notifications;
using Xunit;

namespace NexusOps.UnitTests.Messaging;

public sealed class MessagingTests
{
    [Theory]
    [InlineData(
        RealtimeEvents.TelemetryReceived,
        "telemetry.received")]
    [InlineData(
        RealtimeEvents.DeviceStatusChanged,
        "device.status.changed")]
    [InlineData(
        RealtimeEvents.AlertCreated,
        "alert.created")]
    [InlineData(
        RealtimeEvents.AlertAcknowledged,
        "alert.acknowledged")]
    [InlineData(
        RealtimeEvents.AlertResolved,
        "alert.resolved")]
    public void GetRoutingKey_ShouldReturnCorrectKey(
        string eventName,
        string expected)
    {
        var result =
            EventRoutingKeys.GetRoutingKey(eventName);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetRoutingKey_ShouldRejectUnknownEvent()
    {
        Assert.Throws<ArgumentException>(() =>
            EventRoutingKeys.GetRoutingKey(
                "UnknownEvent"));
    }

    [Fact]
    public void Create_ShouldGenerateIntegrationEvent()
    {
        var integrationEvent =
            IntegrationEvent.Create(
                RealtimeEvents.TelemetryReceived,
                new
                {
                    DeviceId = Guid.NewGuid(),
                    Value = 72.5
                });

        Assert.NotEqual(
            Guid.Empty,
            integrationEvent.EventId);

        Assert.Equal(
            RealtimeEvents.TelemetryReceived,
            integrationEvent.EventType);

        Assert.Equal(
            DateTimeKind.Utc,
            integrationEvent.OccurredAtUtc.Kind);

        Assert.Equal(
            1,
            integrationEvent.Version);

        Assert.Equal(
            72.5,
            integrationEvent.Payload
                .GetProperty("value")
                .GetDouble());
    }

    [Fact]
    public void Create_ShouldGenerateUniqueEventIds()
    {
        var first = IntegrationEvent.Create(
            RealtimeEvents.AlertCreated,
            new { Message = "Test" });

        var second = IntegrationEvent.Create(
            RealtimeEvents.AlertCreated,
            new { Message = "Test" });

        Assert.NotEqual(
            first.EventId,
            second.EventId);
    }
}
