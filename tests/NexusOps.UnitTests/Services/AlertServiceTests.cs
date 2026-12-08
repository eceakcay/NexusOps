using Moq;
using NexusOps.Application.DTOs.Alerts;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using Xunit;

namespace NexusOps.UnitTests.Services;

public class AlertServiceTests
{
    private readonly Mock<IDeviceRepository> _deviceRepositoryMock;
    private readonly Mock<IAlertRepository> _alertRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    private readonly AlertService _service;

    public AlertServiceTests()
    {
        _deviceRepositoryMock = new Mock<IDeviceRepository>();
        _alertRepositoryMock = new Mock<IAlertRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _service = new AlertService(
            _deviceRepositoryMock.Object,
            _alertRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_ShouldCreateAlert()
    {
        // Arrange
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        var request = new CreateAlertRequest(
            deviceId,
            "High temperature detected",
            AlertSeverity.Critical);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(deviceId, result.DeviceId);
        Assert.Equal(request.Message, result.Message);
        Assert.Equal(request.Severity, result.Severity);
        Assert.Equal(AlertStatus.Open, result.Status);
        Assert.Null(result.AcknowledgedAt);
        Assert.Null(result.ResolvedAt);

        _alertRepositoryMock.Verify(
            r => r.AddAsync(
                It.Is<Alert>(a =>
                    a.Id == result.Id &&
                    a.DeviceId == request.DeviceId &&
                    a.Message == request.Message &&
                    a.Severity == request.Severity &&
                    a.Status == AlertStatus.Open),
                It.IsAny<CancellationToken>()),
            Times.Once());

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task CreateAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId, false);

        var request = new CreateAlertRequest(
            deviceId,
            "High temperature detected",
            AlertSeverity.Critical);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CreateAsync(request));

        VerifyNoWrites();
    }

    [Fact]
    public async Task CreateAsync_WithInvalidMessage_ShouldThrowException()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        var request = new CreateAlertRequest(
            deviceId,
            "",
            AlertSeverity.Warning);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.CreateAsync(request));

        VerifyNoWrites();
    }

    [Fact]
    public async Task CreateAsync_WithInvalidSeverity_ShouldThrowException()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        var request = new CreateAlertRequest(
            deviceId,
            "High temperature detected",
            (AlertSeverity)999);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.CreateAsync(request));

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByIdAsync_WhenAlertExists_ShouldReturnAlert()
    {
        var alert = CreateAlert();

        SetupAlert(alert);

        var result = await _service.GetByIdAsync(alert.Id);

        Assert.Equal(alert.Id, result.Id);
        Assert.Equal(alert.DeviceId, result.DeviceId);
        Assert.Equal(alert.Message, result.Message);
        Assert.Equal(alert.Severity, result.Severity);
        Assert.Equal(alert.Status, result.Status);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByIdAsync_WhenAlertDoesNotExist_ShouldThrowException()
    {
        var id = Guid.NewGuid();

        SetupMissingAlert(id);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetByIdAsync(id));

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDeviceIdAsync_ShouldReturnDeviceAlerts()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        IReadOnlyList<Alert> alerts = new List<Alert>
        {
            new Alert(
                deviceId,
                "High temperature",
                AlertSeverity.Critical),

            new Alert(
                deviceId,
                "Connection lost",
                AlertSeverity.Warning)
        };

        _alertRepositoryMock
            .Setup(r => r.GetByDeviceIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(alerts);

        var result = await _service.GetByDeviceIdAsync(deviceId);

        Assert.Equal(2, result.Count);
        Assert.Equal(alerts[0].Id, result[0].Id);
        Assert.Equal(alerts[1].Id, result[1].Id);

        Assert.All(result, alert =>
            Assert.Equal(deviceId, alert.DeviceId));

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDeviceIdAsync_WhenDeviceDoesNotExist_ShouldThrowException()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId, false);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetByDeviceIdAsync(deviceId));

        _alertRepositoryMock.Verify(
            r => r.GetByDeviceIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByDeviceIdAsync_WhenNoAlertsExist_ShouldReturnEmptyList()
    {
        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        _alertRepositoryMock
            .Setup(r => r.GetByDeviceIdAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Alert>());

        var result = await _service.GetByDeviceIdAsync(deviceId);

        Assert.Empty(result);

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByStatusAsync_ShouldReturnMatchingAlerts()
    {
        IReadOnlyList<Alert> alerts = new List<Alert>
        {
            CreateAlert(),
            CreateAlert()
        };

        _alertRepositoryMock
            .Setup(r => r.GetByStatusAsync(
                AlertStatus.Open,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(alerts);

        var result = await _service.GetByStatusAsync(
            AlertStatus.Open);

        Assert.Equal(2, result.Count);

        Assert.All(result, alert =>
            Assert.Equal(AlertStatus.Open, alert.Status));

        _alertRepositoryMock.Verify(
            r => r.GetByStatusAsync(
                AlertStatus.Open,
                It.IsAny<CancellationToken>()),
            Times.Once());

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetByStatusAsync_WithInvalidStatus_ShouldThrowException()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetByStatusAsync((AlertStatus)999));

        _alertRepositoryMock.Verify(
            r => r.GetByStatusAsync(
                It.IsAny<AlertStatus>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetBySeverityAsync_ShouldReturnMatchingAlerts()
    {
        IReadOnlyList<Alert> alerts = new List<Alert>
        {
            CreateAlert(),
            CreateAlert()
        };

        _alertRepositoryMock
            .Setup(r => r.GetBySeverityAsync(
                AlertSeverity.Critical,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(alerts);

        var result = await _service.GetBySeverityAsync(
            AlertSeverity.Critical);

        Assert.Equal(2, result.Count);

        Assert.All(result, alert =>
            Assert.Equal(AlertSeverity.Critical, alert.Severity));

        _alertRepositoryMock.Verify(
            r => r.GetBySeverityAsync(
                AlertSeverity.Critical,
                It.IsAny<CancellationToken>()),
            Times.Once());

        VerifyNoWrites();
    }

    [Fact]
    public async Task GetBySeverityAsync_WithInvalidSeverity_ShouldThrowException()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetBySeverityAsync((AlertSeverity)999));

        _alertRepositoryMock.Verify(
            r => r.GetBySeverityAsync(
                It.IsAny<AlertSeverity>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifyNoWrites();
    }

    [Fact]
    public async Task AcknowledgeAsync_ShouldAcknowledgeAlert()
    {
        var alert = CreateAlert();

        SetupAlert(alert);

        var result = await _service.AcknowledgeAsync(alert.Id);

        Assert.Equal(AlertStatus.Acknowledged, result.Status);
        Assert.NotNull(result.AcknowledgedAt);
        Assert.NotNull(result.UpdatedAt);
        Assert.Null(result.ResolvedAt);

        _alertRepositoryMock.Verify(
            r => r.Update(alert),
            Times.Once());

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task AcknowledgeAsync_WhenAlreadyAcknowledged_ShouldThrowException()
    {
        var alert = CreateAlert();

        alert.Acknowledge();

        var originalAcknowledgedAt = alert.AcknowledgedAt;
        var originalUpdatedAt = alert.UpdatedAt;

        SetupAlert(alert);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.AcknowledgeAsync(alert.Id));

        Assert.Equal(AlertStatus.Acknowledged, alert.Status);
        Assert.Equal(originalAcknowledgedAt, alert.AcknowledgedAt);
        Assert.Equal(originalUpdatedAt, alert.UpdatedAt);

        VerifyNoWrites();
    }

    [Fact]
    public async Task ResolveAsync_ShouldResolveAcknowledgedAlert()
    {
        var alert = CreateAlert();

        alert.Acknowledge();

        SetupAlert(alert);

        var result = await _service.ResolveAsync(alert.Id);

        Assert.Equal(AlertStatus.Resolved, result.Status);
        Assert.NotNull(result.AcknowledgedAt);
        Assert.NotNull(result.ResolvedAt);
        Assert.NotNull(result.UpdatedAt);

        _alertRepositoryMock.Verify(
            r => r.Update(alert),
            Times.Once());

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task ResolveAsync_WhenAlertIsOpen_ShouldThrowException()
    {
        var alert = CreateAlert();

        SetupAlert(alert);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.ResolveAsync(alert.Id));

        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Null(alert.ResolvedAt);

        VerifyNoWrites();
    }

    [Fact]
    public async Task ResolveAsync_WhenAlreadyResolved_ShouldThrowException()
    {
        var alert = CreateAlert();

        alert.Acknowledge();
        alert.Resolve();

        var originalResolvedAt = alert.ResolvedAt;
        var originalUpdatedAt = alert.UpdatedAt;

        SetupAlert(alert);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.ResolveAsync(alert.Id));

        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.Equal(originalResolvedAt, alert.ResolvedAt);
        Assert.Equal(originalUpdatedAt, alert.UpdatedAt);

        VerifyNoWrites();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeState_WhenAlertDoesNotExist_ShouldThrowException(
        bool acknowledge)
    {
        var id = Guid.NewGuid();

        SetupMissingAlert(id);

        if (acknowledge)
        {
            await Assert.ThrowsAsync<NotFoundException>(() =>
                _service.AcknowledgeAsync(id));
        }
        else
        {
            await Assert.ThrowsAsync<NotFoundException>(() =>
                _service.ResolveAsync(id));
        }

        VerifyNoWrites();
    }

    [Fact]
    public async Task CreateAsync_ShouldForwardCancellationToken()
    {
        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationTokenSource.Token;

        var deviceId = Guid.NewGuid();

        SetupDeviceExists(deviceId);

        var request = new CreateAlertRequest(
            deviceId,
            "High temperature detected",
            AlertSeverity.Critical);

        await _service.CreateAsync(
            request,
            cancellationToken);

        _deviceRepositoryMock.Verify(
            r => r.ExistsAsync(
                deviceId,
                cancellationToken),
            Times.Once());

        _alertRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Alert>(),
                cancellationToken),
            Times.Once());

        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                cancellationToken),
            Times.Once());
    }

    private void SetupDeviceExists(
        Guid deviceId,
        bool exists = true)
    {
        _deviceRepositoryMock
            .Setup(r => r.ExistsAsync(
                deviceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists);
    }

    private void SetupAlert(Alert alert)
    {
        _alertRepositoryMock
            .Setup(r => r.GetByIdAsync(
                alert.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(alert);
    }

    private void SetupMissingAlert(Guid id)
    {
        _alertRepositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Alert?)null);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            times);
    }

    private void VerifyNoWrites()
    {
        _alertRepositoryMock.Verify(
            r => r.AddAsync(
                It.IsAny<Alert>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        _alertRepositoryMock.Verify(
            r => r.Update(It.IsAny<Alert>()),
            Times.Never());

        VerifySaveChanges(Times.Never());
    }

    private static Alert CreateAlert()
    {
        return new Alert(
            Guid.NewGuid(),
            "High temperature detected",
            AlertSeverity.Critical);
    }
}
