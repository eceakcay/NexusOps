using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;

namespace NexusOps.Infrastructure.Persistence.Repositories;

public sealed class TelemetryRepository : ITelemetryRepository
{
    private readonly NexusOpsDbContext _context;

    public TelemetryRepository(NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<Telemetry?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.TelemetryRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                telemetry => telemetry.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Telemetry>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TelemetryRecords
            .AsNoTracking()
            .Where(telemetry =>
                telemetry.DeviceId == deviceId)
            .OrderByDescending(telemetry =>
                telemetry.Timestamp)
            .ThenByDescending(telemetry =>
                telemetry.CreatedAt)
            .ThenBy(telemetry => telemetry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Telemetry?> GetLatestAsync(
        Guid deviceId,
        MetricType metricType,
        CancellationToken cancellationToken = default)
    {
        return await _context.TelemetryRecords
            .AsNoTracking()
            .Where(telemetry =>
                telemetry.DeviceId == deviceId &&
                telemetry.MetricType == metricType)
            .OrderByDescending(telemetry =>
                telemetry.Timestamp)
            .ThenByDescending(telemetry =>
                telemetry.CreatedAt)
            .ThenBy(telemetry => telemetry.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Telemetry>> GetByDateRangeAsync(
        Guid deviceId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.TelemetryRecords
            .AsNoTracking()
            .Where(telemetry =>
                telemetry.DeviceId == deviceId &&
                telemetry.Timestamp >= startDate &&
                telemetry.Timestamp <= endDate)
            .OrderBy(telemetry =>
                telemetry.Timestamp)
            .ThenBy(telemetry => telemetry.CreatedAt)
            .ThenBy(telemetry => telemetry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Telemetry telemetry,
        CancellationToken cancellationToken = default)
    {
        await _context.TelemetryRecords.AddAsync(
            telemetry, cancellationToken);
    }
}
