using NexusOps.Domain.Common;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;

namespace NexusOps.Domain.Entities;

public class Alert : BaseEntity
{
    public Guid DeviceId { get; private set; }

    public string Message { get; private set; }

    public AlertSeverity Severity { get; private set; }

    public AlertStatus Status { get; private set; }

    public DateTime? AcknowledgedAt { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public Alert(
        Guid deviceId,
        string message,
        AlertSeverity severity)
    {
        if (deviceId == Guid.Empty)
            throw new DomainException(
                "Device ID cannot be empty.");

        if (string.IsNullOrWhiteSpace(message))
            throw new DomainException(
                "Alert message cannot be empty.");

        if (!Enum.IsDefined(severity))
            throw new DomainException(
                "Invalid alert severity.");

        DeviceId = deviceId;
        Message = message.Trim();
        Severity = severity;
        Status = AlertStatus.Open;
    }

    public void Acknowledge()
    {
        if (Status != AlertStatus.Open)
            throw new DomainException(
                "Only open alerts can be acknowledged.");

        Status = AlertStatus.Acknowledged;
        AcknowledgedAt = DateTime.UtcNow;

        MarkAsUpdated();
    }

    public void Resolve()
    {
        if (Status != AlertStatus.Acknowledged)
            throw new DomainException(
                "Only acknowledged alerts can be resolved.");

        Status = AlertStatus.Resolved;
        ResolvedAt = DateTime.UtcNow;

        MarkAsUpdated();
    }
}
