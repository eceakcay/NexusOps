using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Rules;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Application.Services;

public sealed class AlertEvaluationService
    : IAlertEvaluationService
{
    private readonly IAlertRepository _alertRepository;

    public AlertEvaluationService(
        IAlertRepository alertRepository)
    {
        _alertRepository = alertRepository;
    }

    public async Task EvaluateAsync(
        Telemetry telemetry,
        CancellationToken cancellationToken = default)
    {
        var violatedRules = DefaultAlertRules.All
            .Where(rule =>
                rule.MetricType == telemetry.MetricType &&
                rule.IsViolated(telemetry.Value))
            .ToList();

        if (violatedRules.Count == 0)
        {
            return;
        }

        var existingAlerts =
            await _alertRepository.GetByDeviceIdAsync(
                telemetry.DeviceId,
                cancellationToken);

        foreach (var rule in violatedRules)
        {
            var alreadyExists = existingAlerts.Any(
                alert =>
                    alert.Status != AlertStatus.Resolved &&
                    alert.Message == rule.AlertMessage);

            if (alreadyExists)
            {
                continue;
            }

            var alert = new Alert(
                telemetry.DeviceId,
                rule.AlertMessage,
                rule.Severity);

            await _alertRepository.AddAsync(
                alert,
                cancellationToken);
        }
    }
}
