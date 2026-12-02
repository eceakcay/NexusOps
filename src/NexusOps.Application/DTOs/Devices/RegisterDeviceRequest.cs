using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Devices;

public sealed record RegisterDeviceRequest(
    string Name,
    DeviceType Type,
    string Location);
