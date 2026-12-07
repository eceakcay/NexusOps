using NexusOps.Application.DTOs.Alerts;
using NexusOps.Domain.Entities;

namespace NexusOps.Application.Mappings;

public static class AlertMapper
{
    public static AlertResponse ToResponse(this Alert alert)
    {
        return new AlertResponse(
            alert.Id,
            alert.DeviceId,
            alert.Message,
            alert.Severity,
            alert.Status,
            alert.CreatedAt,
            alert.UpdatedAt,
            alert.AcknowledgedAt,
            alert.ResolvedAt);
    }
}
