using System.Text.Json;

namespace NexusOps.Application.Messaging;

public sealed record IntegrationEvent(
    Guid EventId,
    string EventType,
    DateTime OccurredAtUtc,
    int Version,
    JsonElement Payload)
{
    public static IntegrationEvent Create(
        string eventType,
        object payload)
    {
        return new IntegrationEvent(
            Guid.NewGuid(),
            eventType,
            DateTime.UtcNow,
            1,
            JsonSerializer.SerializeToElement(
                payload,
                new JsonSerializerOptions(
                    JsonSerializerDefaults.Web)));
    }
}
