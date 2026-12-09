using System.ComponentModel.DataAnnotations;
using NexusOps.Domain.Enums;

namespace NexusOps.API.Contracts.Telemetry;

public sealed class RecordTelemetryApiRequest
    : IValidatableObject
{
    [Required]
    public Guid? DeviceId { get; init; }

    [Required]
    [EnumDataType(typeof(MetricType))]
    public MetricType? MetricType { get; init; }

    [Required]
    public double? Value { get; init; }

    [Required]
    public DateTime? Timestamp { get; init; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (DeviceId == Guid.Empty)
        {
            yield return new ValidationResult(
                "Device ID cannot be empty.",
                new[] { nameof(DeviceId) });
        }

        if (Value.HasValue &&
            !double.IsFinite(Value.Value))
        {
            yield return new ValidationResult(
                "Telemetry value must be finite.",
                new[] { nameof(Value) });
        }

        if (Timestamp.HasValue &&
            (Timestamp.Value == default ||
             Timestamp.Value.Kind != DateTimeKind.Utc))
        {
            yield return new ValidationResult(
                "Timestamp must be a valid UTC date.",
                new[] { nameof(Timestamp) });
        }
    }
}
