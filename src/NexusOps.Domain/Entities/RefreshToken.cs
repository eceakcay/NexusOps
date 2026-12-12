using NexusOps.Domain.Common;
using NexusOps.Domain.Exceptions;

namespace NexusOps.Domain.Entities;

public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; }

    public DateTime ExpiresAtUtc { get; private set; }

    public DateTime? RevokedAtUtc { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public bool IsRevoked =>
        RevokedAtUtc.HasValue;

    public RefreshToken(
        Guid userId,
        Guid familyId,
        string tokenHash,
        DateTime expiresAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException(
                "User ID cannot be empty.");
        }

        if (familyId == Guid.Empty)
        {
            throw new DomainException(
                "Token family ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(tokenHash) ||
            tokenHash.Length != 64 ||
            !tokenHash.All(Uri.IsHexDigit))
        {
            throw new DomainException(
                "Invalid refresh token hash.");
        }

        if (expiresAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new DomainException(
                "Expiration date must be UTC.");
        }

        if (expiresAtUtc <= DateTime.UtcNow)
        {
            throw new DomainException(
                "Expiration date must be in the future.");
        }

        UserId = userId;

        FamilyId = familyId;

        TokenHash = tokenHash.ToUpperInvariant();

        ExpiresAtUtc = expiresAtUtc;
    }

    // EF Core materialization constructor
    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    public bool IsExpired(DateTime utcNow)
    {
        ValidateUtc(utcNow);

        return utcNow >= ExpiresAtUtc;
    }

    public bool IsActive(DateTime utcNow)
    {
        return !IsRevoked &&
            !IsExpired(utcNow);
    }

    public void Revoke(DateTime utcNow)
    {
        ValidateUtc(utcNow);

        if (IsRevoked)
        {
            return;
        }

        RevokedAtUtc = utcNow;

        MarkAsUpdated();
    }

    public void Rotate(
        RefreshToken replacement,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(
            replacement);

        ValidateUtc(utcNow);

        if (!IsActive(utcNow))
        {
            throw new DomainException(
                "Inactive refresh tokens cannot be rotated.");
        }

        if (replacement.Id == Id ||
            replacement.UserId != UserId ||
            replacement.FamilyId != FamilyId ||
            replacement.TokenHash == TokenHash ||
            !replacement.IsActive(utcNow))
        {
            throw new DomainException(
                "Invalid replacement refresh token.");
        }

        ReplacedByTokenId = replacement.Id;

        Revoke(utcNow);
    }

    private static void ValidateUtc(
        DateTime timestamp)
    {
        if (timestamp.Kind != DateTimeKind.Utc)
        {
            throw new DomainException(
                "Timestamp must be UTC.");
        }
    }
}
