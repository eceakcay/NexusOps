namespace NexusOps.API.Communication.Tcp.Models;

public sealed record TcpResponse(
    bool Success,
    string Type,
    string Message,
    object? Data = null);
