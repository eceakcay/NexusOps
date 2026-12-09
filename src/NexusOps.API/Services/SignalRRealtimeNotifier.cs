using Microsoft.AspNetCore.SignalR;
using NexusOps.API.Hubs;
using NexusOps.Application.Interfaces.Services;

namespace NexusOps.API.Services;

public sealed class SignalRRealtimeNotifier
    : IRealtimeNotifier
{
    private readonly IHubContext<NexusOpsHub> _hubContext;

    private readonly ILogger<SignalRRealtimeNotifier> _logger;

    public SignalRRealtimeNotifier(
        IHubContext<NexusOpsHub> hubContext,
        ILogger<SignalRRealtimeNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishAsync(
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync(
                eventName,
                payload,
                cancellationToken);

            _logger.LogDebug(
                "SignalR event published: {EventName}",
                eventName);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug(
                "SignalR publication cancelled: {EventName}",
                eventName);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to publish SignalR event: {EventName}",
                eventName);
        }
    }
}
