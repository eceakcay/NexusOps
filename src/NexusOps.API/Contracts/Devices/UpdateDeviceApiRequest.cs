using System.ComponentModel.DataAnnotations;

namespace NexusOps.API.Contracts.Devices;

public sealed class UpdateDeviceApiRequest
{
    [Required]
    [StringLength(200)]
    public string? Name { get; init; }

    [Required]
    [StringLength(250)]
    public string? Location { get; init; }
}
