namespace NexusOps.Simulator.Models;

public sealed record TelemetryRequest(
    Guid DeviceId,
    int MetricType,
    double Value,
    DateTime Timestamp);
