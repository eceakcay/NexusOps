using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Infrastructure.Persistence.Repositories;

public sealed class AlertRepository : IAlertRepository
{
    private readonly NexusOpsDbContext _context;

    public AlertRepository(NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<Alert?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Alerts
            .FirstOrDefaultAsync(
                alert => alert.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Alert>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(alert => alert.DeviceId == deviceId)
            .OrderByDescending(alert => alert.CreatedAt)
            .ThenBy(alert => alert.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Alert>> GetByStatusAsync(
        AlertStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(alert => alert.Status == status)
            .OrderByDescending(alert => alert.CreatedAt)
            .ThenBy(alert => alert.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Alert>> GetBySeverityAsync(
        AlertSeverity severity,
        CancellationToken cancellationToken = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(alert => alert.Severity == severity)
            .OrderByDescending(alert => alert.CreatedAt)
            .ThenBy(alert => alert.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Alert alert,
        CancellationToken cancellationToken = default)
    {
        await _context.Alerts.AddAsync(
            alert, cancellationToken);
    }

    public void Update(Alert alert)
    {
        if (_context.Entry(alert).State == EntityState.Detached)
        {
            _context.Alerts.Update(alert);
        }
    }
}
