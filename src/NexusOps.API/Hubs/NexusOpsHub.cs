using Microsoft.AspNetCore.SignalR;

namespace NexusOps.API.Hubs;

public sealed class NexusOpsHub : Hub
{
    private readonly ILogger<NexusOpsHub> _logger;

    public NexusOpsHub(
        ILogger<NexusOpsHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "SignalR client connected: {ConnectionId}",
            Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(
        Exception? exception)
    {
        _logger.LogInformation(
            "SignalR client disconnected: {ConnectionId}",
            Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }
}
