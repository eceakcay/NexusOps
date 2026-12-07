using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Alerts;

public sealed record AlertResponse(
    Guid Id,
    Guid DeviceId,
    string Message,
    AlertSeverity Severity,
    AlertStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? AcknowledgedAt,
    DateTime? ResolvedAt);
