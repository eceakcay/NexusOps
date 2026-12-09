namespace NexusOps.Simulator.Communication.Tcp.Models;

public sealed record TcpRequest(
    string Type,
    object Payload);
