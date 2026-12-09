namespace NexusOps.Simulator.Models;

public sealed record SimulatedDevice(
    Guid Id,
    string Name,
    int DeviceType,
    int MetricType,
    string Location);
