using System.ComponentModel.DataAnnotations;
using NexusOps.Domain.Enums;

namespace NexusOps.API.Contracts.Alerts;

public sealed class CreateAlertApiRequest
    : IValidatableObject
{
    [Required]
    public Guid? DeviceId { get; init; }

    [Required]
    [StringLength(1000)]
    public string? Message { get; init; }

    [Required]
    [EnumDataType(typeof(AlertSeverity))]
    public AlertSeverity? Severity { get; init; }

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
