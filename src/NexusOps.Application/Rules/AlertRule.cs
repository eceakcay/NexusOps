using NexusOps.Domain.Enums;

namespace NexusOps.Application.Rules;

public sealed record AlertRule(
    string Code,
    MetricType MetricType,
    double Threshold,
    AlertSeverity Severity,
    string Message)
{
    public bool IsViolated(double value)
    {
        return value > Threshold;
    }

    public string AlertMessage =>
        $"[AUTO:{Code}] {Message}";
}
