using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using Xunit;

namespace NexusOps.UnitTests.Entities;

public class AlertTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateAlert()
    {
        // Arrange
        var deviceId = Guid.NewGuid();

        // Act
        var alert = new Alert(
            deviceId,
            "High temperature detected.",
            AlertSeverity.Critical);

        // Assert
        Assert.NotEqual(Guid.Empty, alert.Id);
        Assert.Equal(deviceId, alert.DeviceId);
        Assert.Equal("High temperature detected.", alert.Message);
        Assert.Equal(AlertSeverity.Critical, alert.Severity);
        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Null(alert.AcknowledgedAt);
        Assert.Null(alert.ResolvedAt);
    }

    [Fact]
    public void Constructor_WithEmptyDeviceId_ShouldThrowException()
    {
        Assert.Throws<DomainException>(() =>
            new Alert(
                Guid.Empty,
                "High temperature.",
                AlertSeverity.Warning));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithInvalidMessage_ShouldThrowException(
        string? message)
    {
        Assert.Throws<DomainException>(() =>
            new Alert(
                Guid.NewGuid(),
                message!,
                AlertSeverity.Warning));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public void Constructor_WithInvalidSeverity_ShouldThrowException(
        int severity)
    {
        Assert.Throws<DomainException>(() =>
            new Alert(
                Guid.NewGuid(),
                "Device error.",
                (AlertSeverity)severity));
    }

    [Fact]
    public void Constructor_ShouldTrimMessage()
    {
        var alert = new Alert(
            Guid.NewGuid(),
            "  High temperature.  ",
            AlertSeverity.Warning);

        Assert.Equal("High temperature.", alert.Message);
    }

    [Fact]
    public void Acknowledge_WhenOpen_ShouldUpdateStatus()
    {
        // Arrange
        var alert = CreateAlert();

        // Act
        alert.Acknowledge();

        // Assert
        Assert.Equal(AlertStatus.Acknowledged, alert.Status);
        Assert.NotNull(alert.AcknowledgedAt);
        Assert.NotNull(alert.UpdatedAt);
        Assert.Null(alert.ResolvedAt);
        Assert.Equal(
            DateTimeKind.Utc,
            alert.AcknowledgedAt.Value.Kind);
    }

    [Fact]
    public void Acknowledge_WhenAlreadyAcknowledged_ShouldThrowException()
    {
        var alert = CreateAlert();
        alert.Acknowledge();

        Assert.Throws<DomainException>(() =>
            alert.Acknowledge());
    }

    [Fact]
    public void Acknowledge_WhenResolved_ShouldThrowException()
    {
        var alert = CreateAlert();

        alert.Acknowledge();
        alert.Resolve();

        Assert.Throws<DomainException>(() =>
            alert.Acknowledge());
    }

    [Fact]
    public void Resolve_WhenAcknowledged_ShouldUpdateStatus()
    {
        // Arrange
        var alert = CreateAlert();
        alert.Acknowledge();

        // Act
        alert.Resolve();

        // Assert
        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.NotNull(alert.AcknowledgedAt);
        Assert.NotNull(alert.ResolvedAt);
        Assert.NotNull(alert.UpdatedAt);
        Assert.Equal(
            DateTimeKind.Utc,
            alert.ResolvedAt.Value.Kind);
    }

    [Fact]
    public void Resolve_WhenOpen_ShouldThrowException()
    {
        var alert = CreateAlert();

        Assert.Throws<DomainException>(() =>
            alert.Resolve());
    }

    [Fact]
    public void Resolve_WhenAlreadyResolved_ShouldThrowException()
    {
        var alert = CreateAlert();

        alert.Acknowledge();
        alert.Resolve();

        Assert.Throws<DomainException>(() =>
            alert.Resolve());
    }

    [Fact]
    public void InvalidTransition_ShouldPreserveAlertState()
    {
        var alert = CreateAlert();

        Assert.Throws<DomainException>(() =>
            alert.Resolve());

        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Null(alert.AcknowledgedAt);
        Assert.Null(alert.ResolvedAt);
        Assert.Null(alert.UpdatedAt);
    }

    private static Alert CreateAlert()
    {
        return new Alert(
            Guid.NewGuid(),
            "High temperature detected.",
            AlertSeverity.Critical);
    }
}
