using Moq;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using Xunit;

namespace NexusOps.UnitTests.Application.Services;

public sealed class AlertEvaluationServiceTests
{
    private readonly Mock<IAlertRepository> _repositoryMock;
    private readonly AlertEvaluationService _service;

    public AlertEvaluationServiceTests()
    {
        _repositoryMock = new Mock<IAlertRepository>();

        _repositoryMock
            .Setup(repository => repository.GetByDeviceIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Alert>());

        _service = new AlertEvaluationService(
            _repositoryMock.Object);
    }

    [Theory]
    [InlineData(MetricType.Temperature, 81,
        AlertSeverity.Critical)]
    [InlineData(MetricType.Pressure, 9.5,
        AlertSeverity.Warning)]
    [InlineData(MetricType.Humidity, 76,
        AlertSeverity.Warning)]
    public async Task EvaluateAsync_ShouldCreateAlert_WhenThresholdExceeded(
        MetricType metricType,
        double value,
        AlertSeverity severity)
    {
        var telemetry = new Telemetry(
            Guid.NewGuid(),
            metricType,
            value,
            DateTime.UtcNow);

        await _service.EvaluateAsync(telemetry);

        _repositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<Alert>(alert =>
                    alert.DeviceId == telemetry.DeviceId &&
                    alert.Severity == severity &&
                    alert.Status == AlertStatus.Open),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(MetricType.Temperature, 79)]
    [InlineData(MetricType.Temperature, 80)]
    [InlineData(MetricType.Pressure, 8)]
    [InlineData(MetricType.Pressure, 9)]
    [InlineData(MetricType.Humidity, 74)]
    [InlineData(MetricType.Humidity, 75)]
    [InlineData(MetricType.Energy, 500)]
    [InlineData(MetricType.Motion, 1)]
    public async Task EvaluateAsync_ShouldNotCreateAlert_WhenRuleNotViolated(
        MetricType metricType,
        double value)
    {
        var telemetry = new Telemetry(
            Guid.NewGuid(),
            metricType,
            value,
            DateTime.UtcNow);

        await _service.EvaluateAsync(telemetry);

        _repositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Alert>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _repositoryMock.Verify(
            repository => repository.GetByDeviceIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EvaluateAsync_ShouldNotCreateDuplicateAlert(
        bool acknowledged)
    {
        var deviceId = Guid.NewGuid();

        var existingAlert = new Alert(
            deviceId,
            "[AUTO:HIGH_TEMPERATURE] Temperature exceeded 80 C.",
            AlertSeverity.Critical);

        if (acknowledged)
        {
            existingAlert.Acknowledge();
        }

        _repositoryMock
            .Setup(repository => repository.GetByDeviceIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existingAlert });

        var telemetry = new Telemetry(
            deviceId,
            MetricType.Temperature,
            90,
            DateTime.UtcNow);

        await _service.EvaluateAsync(telemetry);

        _repositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Alert>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldCreateNewAlert_WhenPreviousAlertResolved()
    {
        var deviceId = Guid.NewGuid();

        var existingAlert = new Alert(
            deviceId,
            "[AUTO:HIGH_TEMPERATURE] Temperature exceeded 80 C.",
            AlertSeverity.Critical);

        existingAlert.Acknowledge();
        existingAlert.Resolve();

        _repositoryMock
            .Setup(repository => repository.GetByDeviceIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existingAlert });

        var telemetry = new Telemetry(
            deviceId,
            MetricType.Temperature,
            85,
            DateTime.UtcNow);

        await _service.EvaluateAsync(telemetry);

        _repositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<Alert>(alert =>
                    alert.DeviceId == deviceId &&
                    alert.Status == AlertStatus.Open),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldCreateAlert_WhenExistingAlertIsDifferent()
    {
        var deviceId = Guid.NewGuid();

        var existingAlert = new Alert(
            deviceId,
            "Manual maintenance alert.",
            AlertSeverity.Warning);

        _repositoryMock
            .Setup(repository => repository.GetByDeviceIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existingAlert });

        var telemetry = new Telemetry(
            deviceId,
            MetricType.Temperature,
            85,
            DateTime.UtcNow);

        await _service.EvaluateAsync(telemetry);

        _repositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<Alert>(alert =>
                    alert.Severity == AlertSeverity.Critical),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
