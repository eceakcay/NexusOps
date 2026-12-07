using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Domain.Entities;

namespace NexusOps.Application.Mappings;

public static class TelemetryMapper
{
    public static TelemetryResponse ToResponse(
        this Telemetry telemetry)
    {
        return new TelemetryResponse(
            telemetry.Id,
            telemetry.DeviceId,
            telemetry.MetricType,
            telemetry.Value,
            telemetry.Timestamp,
            telemetry.CreatedAt);
    }
}
