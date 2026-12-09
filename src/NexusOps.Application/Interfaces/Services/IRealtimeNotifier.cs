namespace NexusOps.Application.Interfaces.Services;

public interface IRealtimeNotifier
{
    Task PublishAsync(
        string eventName,
        object payload,
        CancellationToken cancellationToken = default);
}
