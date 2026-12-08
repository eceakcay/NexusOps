using System.Text.Json;

namespace NexusOps.Simulator.Communication.Tcp.Models;

public sealed record TcpResponse(
    bool Success,
    string Type,
    string Message,
    JsonElement? Data);
