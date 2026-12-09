using NexusOps.Domain.Entities;

namespace NexusOps.Application.Interfaces.Services;

public interface IAlertEvaluationService
{
    Task EvaluateAsync(
        Telemetry telemetry,
        CancellationToken cancellationToken = default);
}
