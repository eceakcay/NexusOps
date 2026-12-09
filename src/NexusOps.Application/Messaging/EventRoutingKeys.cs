using NexusOps.Application.Notifications;

namespace NexusOps.Application.Messaging;

public static class EventRoutingKeys
{
    public static string GetRoutingKey(
        string eventName)
    {
        return eventName switch
        {
            RealtimeEvents.TelemetryReceived =>
                "telemetry.received",

            RealtimeEvents.DeviceStatusChanged =>
                "device.status.changed",

            RealtimeEvents.AlertCreated =>
                "alert.created",

            RealtimeEvents.AlertAcknowledged =>
                "alert.acknowledged",

            RealtimeEvents.AlertResolved =>
                "alert.resolved",

            _ => throw new ArgumentException(
                $"Unsupported event type: {eventName}",
                nameof(eventName))
        };
    }
}
