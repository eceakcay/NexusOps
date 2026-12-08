using System.Text.Json;

namespace NexusOps.API.Communication.Tcp.Models;

public sealed record TcpRequest(
    string Type,
    JsonElement Payload);
