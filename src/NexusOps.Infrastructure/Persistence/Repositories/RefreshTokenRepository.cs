using Microsoft.EntityFrameworkCore;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository
    : IRefreshTokenRepository
{
    private readonly NexusOpsDbContext _context;

    public RefreshTokenRepository(
        NexusOpsDbContext context)
    {
        _context = context;
    }

    public async Task<RefreshToken?> GetByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return null;
        }

        var normalizedHash =
            tokenHash.ToUpperInvariant();

        return await _context.RefreshTokens
            .FirstOrDefaultAsync(
                token =>
                    token.TokenHash == normalizedHash,
                cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>>
        GetByFamilyIdAsync(
            Guid familyId,
            CancellationToken cancellationToken = default)
    {
        return await _context.RefreshTokens
            .Where(token =>
                token.FamilyId == familyId)
            .OrderBy(token => token.CreatedAt)
            .ThenBy(token => token.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>>
        GetByUserIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
    {
        return await _context.RefreshTokens
            .Where(token =>
                token.UserId == userId)
            .OrderByDescending(
                token => token.CreatedAt)
            .ThenBy(token => token.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens.AddAsync(
            refreshToken,
            cancellationToken);
    }

    public void Update(
        RefreshToken refreshToken)
    {
        if (_context.Entry(refreshToken).State ==
            EntityState.Detached)
        {
            throw new InvalidOperationException(
                "Refresh token must be tracked.");
        }
    }
}
