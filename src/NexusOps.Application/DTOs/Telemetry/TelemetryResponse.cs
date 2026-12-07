using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Telemetry;

public sealed record TelemetryResponse(
    Guid Id,
    Guid DeviceId,
    MetricType MetricType,
    double Value,
    DateTime Timestamp,
    DateTime CreatedAt);
