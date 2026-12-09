using NexusOps.Domain.Enums;

namespace NexusOps.Application.Rules;

public static class DefaultAlertRules
{
    public static IReadOnlyList<AlertRule> All { get; } =
        Array.AsReadOnly(new[]
        {
            new AlertRule(
                "HIGH_TEMPERATURE",
                MetricType.Temperature,
                80,
                AlertSeverity.Critical,
                "Temperature exceeded 80 C."),

            new AlertRule(
                "HIGH_PRESSURE",
                MetricType.Pressure,
                9,
                AlertSeverity.Warning,
                "Pressure exceeded 9 bar."),

            new AlertRule(
                "HIGH_HUMIDITY",
                MetricType.Humidity,
                75,
                AlertSeverity.Warning,
                "Humidity exceeded 75 percent.")
        });
}
