using NexusOps.Application.Interfaces.Messaging;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Messaging;

namespace NexusOps.API.Services;

public sealed class CompositeRealtimeNotifier
    : IRealtimeNotifier
{
    private readonly SignalRRealtimeNotifier
        _signalRNotifier;

    private readonly IEventPublisher?
        _eventPublisher;

    private readonly ILogger<CompositeRealtimeNotifier>
        _logger;

    public CompositeRealtimeNotifier(
        SignalRRealtimeNotifier signalRNotifier,
        ILogger<CompositeRealtimeNotifier> logger,
        IEventPublisher? eventPublisher = null)
    {
        _signalRNotifier = signalRNotifier;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task PublishAsync(
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        await _signalRNotifier.PublishAsync(
            eventName,
            payload,
            cancellationToken);

        if (_eventPublisher is null)
        {
            return;
        }

        try
        {
            var integrationEvent =
                IntegrationEvent.Create(
                    eventName,
                    payload);

            await _eventPublisher.PublishAsync(
                integrationEvent,
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "RabbitMQ publication failed for {EventName}. " +
                "The database operation has already completed.",
                eventName);
        }
    }
}
