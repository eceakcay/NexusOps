using NexusOps.Application.Interfaces;

namespace NexusOps.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly NexusOpsDbContext _context;

    public UnitOfWork(NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(
            cancellationToken);
    }
}
