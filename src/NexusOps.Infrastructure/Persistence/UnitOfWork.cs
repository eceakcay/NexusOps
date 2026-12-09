using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Mappings;
using NexusOps.Application.Notifications;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly NexusOpsDbContext _context;

    private readonly IRealtimeNotifier? _realtimeNotifier;

    public UnitOfWork(
        NexusOpsDbContext context,
        IRealtimeNotifier? realtimeNotifier = null)
    {
        _context = context;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        var notifications = CollectNotifications();

        var affectedRows =
            await _context.SaveChangesAsync(
                cancellationToken);

        if (_realtimeNotifier is not null)
        {
            foreach (var notification in notifications)
            {
                await _realtimeNotifier.PublishAsync(
                    notification.EventName,
                    notification.Payload,
                    CancellationToken.None);
            }
        }

        return affectedRows;
    }

    private List<RealtimeNotification> CollectNotifications()
    {
        var notifications =
            new List<RealtimeNotification>();

        if (_realtimeNotifier is null)
        {
            return notifications;
        }

        _context.ChangeTracker.DetectChanges();

        foreach (var entry in
            _context.ChangeTracker.Entries<Telemetry>())
        {
            if (entry.State == EntityState.Added)
            {
                notifications.Add(
                    new RealtimeNotification(
                        RealtimeEvents.TelemetryReceived,
                        entry.Entity.ToResponse()));
            }
        }

        foreach (var entry in
            _context.ChangeTracker.Entries<Device>())
        {
            if (entry.State != EntityState.Modified)
            {
                continue;
            }

            var statusProperty =
                entry.Property(device => device.Status);

            if (statusProperty.OriginalValue !=
                statusProperty.CurrentValue)
            {
                notifications.Add(
                    new RealtimeNotification(
                        RealtimeEvents.DeviceStatusChanged,
                        entry.Entity.ToResponse()));
            }
        }

        foreach (var entry in
            _context.ChangeTracker.Entries<Alert>())
        {
            if (entry.State == EntityState.Added)
            {
                notifications.Add(
                    new RealtimeNotification(
                        RealtimeEvents.AlertCreated,
                        entry.Entity.ToResponse()));

                continue;
            }

            if (entry.State != EntityState.Modified)
            {
                continue;
            }

            var statusProperty =
                entry.Property(alert => alert.Status);

            if (statusProperty.OriginalValue ==
                statusProperty.CurrentValue)
            {
                continue;
            }

            var eventName =
                statusProperty.CurrentValue switch
                {
                    AlertStatus.Acknowledged =>
                        RealtimeEvents.AlertAcknowledged,

                    AlertStatus.Resolved =>
                        RealtimeEvents.AlertResolved,

                    _ => null
                };

            if (eventName is not null)
            {
                notifications.Add(
                    new RealtimeNotification(
                        eventName,
                        entry.Entity.ToResponse()));
            }
        }

        return notifications;
    }

    private sealed record RealtimeNotification(
        string EventName,
        object Payload);
}
