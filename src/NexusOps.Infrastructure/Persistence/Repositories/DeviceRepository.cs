using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Repositories;

public sealed class DeviceRepository : IDeviceRepository
{
    private readonly NexusOpsDbContext _context;

    public DeviceRepository(NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<Device?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .FirstOrDefaultAsync(
                device => device.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Device>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .AsNoTracking()
            .OrderBy(device => device.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .AnyAsync(
                device => device.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(
        Device device,
        CancellationToken cancellationToken = default)
    {
        await _context.Devices.AddAsync(
            device, cancellationToken);
    }

    public void Update(Device device)
    {
        if (_context.Entry(device).State == EntityState.Detached)
        {
            _context.Devices.Update(device);
        }
    }

    public void Delete(Device device)
    {
        _context.Devices.Remove(device);
    }
}
