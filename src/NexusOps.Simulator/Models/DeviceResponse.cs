namespace NexusOps.Simulator.Models;

public sealed record DeviceResponse(
    Guid Id,
    string Name,
    int Type,
    int Status,
    string Location);
