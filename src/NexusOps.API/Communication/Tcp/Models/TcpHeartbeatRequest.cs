using System.ComponentModel.DataAnnotations;

namespace NexusOps.API.Communication.Tcp.Models;

public sealed class TcpHeartbeatRequest
    : IValidatableObject
{
    [Required]
    public Guid? DeviceId { get; init; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (DeviceId == Guid.Empty)
        {
            yield return new ValidationResult(
                "Device ID cannot be empty.",
                new[] { nameof(DeviceId) });
        }
    }
}
