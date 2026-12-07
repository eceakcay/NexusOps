using NexusOps.Application.DTOs.Devices;
using NexusOps.Domain.Entities;

namespace NexusOps.Application.Mappings;

public static class DeviceMapper
{
    public static DeviceResponse ToResponse(this Device device)
    {
        return new DeviceResponse(
            device.Id,
            device.Name,
            device.Type,
            device.Status,
            device.Location,
            device.CreatedAt,
            device.UpdatedAt,
            device.LastSeenAt);
    }
}
