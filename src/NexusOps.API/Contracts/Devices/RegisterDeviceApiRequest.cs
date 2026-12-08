using System.ComponentModel.DataAnnotations;
using NexusOps.Domain.Enums;

namespace NexusOps.API.Contracts.Devices;

public sealed class RegisterDeviceApiRequest
{
    [Required]
    [StringLength(200)]
    public string? Name { get; init; }

    [Required]
    [EnumDataType(typeof(DeviceType))]
    public DeviceType? Type { get; init; }

    [Required]
    [StringLength(250)]
    public string? Location { get; init; }
}
