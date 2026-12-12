using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly NexusOpsDbContext _context;

    public UserRepository(NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(
                user => user.Id == id,
                cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        return await _context.Users
            .FirstOrDefaultAsync(
                user => user.Email == normalizedEmail,
                cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(user => user.FullName)
            .ThenBy(user => user.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        return await _context.Users
            .AnyAsync(
                user => user.Email == normalizedEmail,
                cancellationToken);
    }

    public async Task AddAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(
            user,
            cancellationToken);
    }

    public void Update(User user)
    {
        if (_context.Entry(user).State ==
            EntityState.Detached)
        {
            _context.Users.Update(user);
        }
    }
}
