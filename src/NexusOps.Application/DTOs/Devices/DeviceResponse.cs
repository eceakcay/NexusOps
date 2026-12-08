using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Devices;

public sealed record DeviceResponse(
    Guid Id,
    string Name,
    DeviceType Type,
    DeviceStatus Status,
    string Location,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? LastSeenAt);
