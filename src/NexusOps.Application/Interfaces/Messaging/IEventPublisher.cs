using NexusOps.Application.Messaging;

namespace NexusOps.Application.Interfaces.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default);
}
