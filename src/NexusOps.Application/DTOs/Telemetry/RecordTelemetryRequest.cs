using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Telemetry;

public sealed record RecordTelemetryRequest(
    Guid DeviceId,
    MetricType MetricType,
    double Value,
    DateTime Timestamp);
