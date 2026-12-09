using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;

namespace NexusOps.Infrastructure.Services;

public sealed class DeviceOfflineMonitor
    : IDeviceOfflineMonitor
{
    private const string OfflineAlertMessage =
        "[AUTO:DEVICE_OFFLINE] Device communication lost.";

    private readonly NexusOpsDbContext _context;

    public DeviceOfflineMonitor(
        NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<int> MarkOfflineDevicesAsync(
        DateTime cutoffUtc,
        CancellationToken cancellationToken = default)
    {
        if (cutoffUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Cutoff must be specified in UTC.",
                nameof(cutoffUtc));
        }

        var candidateIds = await _context.Devices
            .AsNoTracking()
            .Where(device =>
                device.Status == DeviceStatus.Online &&
                device.LastSeenAt.HasValue &&
                device.LastSeenAt.Value <= cutoffUtc)
            .Select(device => device.Id)
            .ToListAsync(cancellationToken);

        var offlineCount = 0;

        foreach (var deviceId in candidateIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        cancellationToken);

            var now = DateTime.UtcNow;

            var affectedRows = await _context.Devices
                .Where(device =>
                    device.Id == deviceId &&
                    device.Status == DeviceStatus.Online &&
                    device.LastSeenAt.HasValue &&
                    device.LastSeenAt.Value <= cutoffUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            device => device.Status,
                            DeviceStatus.Offline)
                        .SetProperty(
                            device => device.UpdatedAt,
                            (DateTime?)now),
                    cancellationToken);

            if (affectedRows == 0)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                continue;
            }

            var activeAlertExists =
                await _context.Alerts.AnyAsync(
                    alert =>
                        alert.DeviceId == deviceId &&
                        alert.Message == OfflineAlertMessage &&
                        alert.Status != AlertStatus.Resolved,
                    cancellationToken);

            if (!activeAlertExists)
            {
                var alert = new Alert(
                    deviceId,
                    OfflineAlertMessage,
                    AlertSeverity.Warning);

                await _context.Alerts.AddAsync(
                    alert,
                    cancellationToken);

                await _context.SaveChangesAsync(
                    cancellationToken);
            }

            await transaction.CommitAsync(
                cancellationToken);

            offlineCount++;
        }

        return offlineCount;
    }
}
