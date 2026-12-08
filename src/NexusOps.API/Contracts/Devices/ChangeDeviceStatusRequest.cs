using System.ComponentModel.DataAnnotations;
using NexusOps.Domain.Enums;

namespace NexusOps.API.Contracts.Devices;

public sealed record ChangeDeviceStatusRequest(
    [Required]
    [EnumDataType(typeof(DeviceStatus))]
    DeviceStatus? Status);
