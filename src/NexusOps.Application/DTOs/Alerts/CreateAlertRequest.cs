using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Alerts;

public sealed record CreateAlertRequest(
    Guid DeviceId,
    string Message,
    AlertSeverity Severity);
