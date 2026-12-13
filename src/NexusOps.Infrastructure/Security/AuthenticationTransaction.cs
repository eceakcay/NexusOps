using System.Data;
using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Infrastructure.Persistence;

namespace NexusOps.Infrastructure.Security;

public sealed class AuthenticationTransaction
    : IAuthenticationTransaction
{
    private readonly NexusOpsDbContext _context;

    public AuthenticationTransaction(
        NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        try
        {
            // Serialize authentication operations across
            // application instances using PostgreSQL.
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(81720341)",
                cancellationToken);

            var result = await operation(
                cancellationToken);

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return result;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);
            }
            finally
            {
                _context.ChangeTracker.Clear();
            }

            throw;
        }
    }
}
