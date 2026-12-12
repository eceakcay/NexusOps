using NexusOps.Domain.Entities;
using NexusOps.Domain.Exceptions;
using Xunit;

namespace NexusOps.UnitTests.Entities;

public sealed class RefreshTokenTests
{
    private static readonly Guid UserId =
        Guid.NewGuid();

    private static readonly Guid FamilyId =
        Guid.NewGuid();

    private const string ValidHash =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public void Constructor_ShouldCreateRefreshToken()
    {
        var token = CreateToken();

        Assert.NotEqual(Guid.Empty, token.Id);

        Assert.Equal(UserId, token.UserId);

        Assert.Equal(FamilyId, token.FamilyId);

        Assert.Equal(ValidHash, token.TokenHash);

        Assert.False(token.IsRevoked);

        Assert.Null(token.RevokedAtUtc);

        Assert.Null(token.ReplacedByTokenId);

        Assert.Null(token.UpdatedAt);

        Assert.True(
            token.IsActive(DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyUserId()
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                Guid.Empty,
                FamilyId,
                ValidHash,
                DateTime.UtcNow.AddDays(7)));
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyFamilyId()
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                UserId,
                Guid.Empty,
                ValidHash,
                DateTime.UtcNow.AddDays(7)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("invalid-hash")]
    public void Constructor_ShouldRejectInvalidHash(
        string? hash)
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                UserId,
                FamilyId,
                hash!,
                DateTime.UtcNow.AddDays(7)));
    }

    [Fact]
    public void Constructor_ShouldRejectNonHexadecimalHash()
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                UserId,
                FamilyId,
                new string('Z', 64),
                DateTime.UtcNow.AddDays(7)));
    }

    [Fact]
    public void Constructor_ShouldNormalizeHash()
    {
        var token = new RefreshToken(
            UserId,
            FamilyId,
            ValidHash.ToLowerInvariant(),
            DateTime.UtcNow.AddDays(7));

        Assert.Equal(
            ValidHash,
            token.TokenHash);
    }

    [Fact]
    public void Constructor_ShouldRejectExpiredToken()
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                UserId,
                FamilyId,
                ValidHash,
                DateTime.UtcNow.AddDays(-1)));
    }

    [Fact]
    public void Constructor_ShouldRejectNonUtcExpiration()
    {
        Assert.Throws<DomainException>(() =>
            new RefreshToken(
                UserId,
                FamilyId,
                ValidHash,
                DateTime.Now.AddDays(7)));
    }

    [Fact]
    public void IsExpired_ShouldReturnFalseBeforeExpiration()
    {
        var token = CreateToken();

        Assert.False(
            token.IsExpired(DateTime.UtcNow));
    }

    [Fact]
    public void IsExpired_ShouldReturnTrueAtExpiration()
    {
        var token = CreateToken();

        Assert.True(
            token.IsExpired(token.ExpiresAtUtc));
    }

    [Fact]
    public void IsActive_ShouldReturnFalseAfterExpiration()
    {
        var token = CreateToken();

        Assert.False(
            token.IsActive(
                token.ExpiresAtUtc.AddSeconds(1)));
    }

    [Fact]
    public void Revoke_ShouldMarkTokenAsRevoked()
    {
        var token = CreateToken();

        var now = DateTime.UtcNow;

        token.Revoke(now);

        Assert.True(token.IsRevoked);

        Assert.Equal(
            now,
            token.RevokedAtUtc);

        Assert.False(token.IsActive(now));

        Assert.NotNull(token.UpdatedAt);
    }

    [Fact]
    public void Revoke_ShouldPreserveOriginalRevocationTime()
    {
        var token = CreateToken();

        var firstRevocation = DateTime.UtcNow;

        token.Revoke(firstRevocation);

        token.Revoke(
            firstRevocation.AddMinutes(1));

        Assert.Equal(
            firstRevocation,
            token.RevokedAtUtc);
    }

    [Fact]
    public void Revoke_ShouldRejectNonUtcTimestamp()
    {
        var token = CreateToken();

        Assert.Throws<DomainException>(() =>
            token.Revoke(DateTime.Now));
    }

    [Fact]
    public void Rotate_ShouldRevokeCurrentToken()
    {
        var token = CreateToken();

        var replacement = CreateReplacement();

        var now = DateTime.UtcNow;

        token.Rotate(replacement, now);

        Assert.True(token.IsRevoked);

        Assert.Equal(
            replacement.Id,
            token.ReplacedByTokenId);

        Assert.Equal(
            now,
            token.RevokedAtUtc);

        Assert.True(replacement.IsActive(now));

        Assert.Equal(
            token.FamilyId,
            replacement.FamilyId);
    }

    [Fact]
    public void Rotate_ShouldRejectRevokedToken()
    {
        var token = CreateToken();

        var now = DateTime.UtcNow;

        token.Revoke(now);

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                CreateReplacement(),
                now));
    }

    [Fact]
    public void Rotate_ShouldRejectExpiredToken()
    {
        var token = CreateToken();

        var replacement = CreateReplacement();

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                replacement,
                token.ExpiresAtUtc));
    }

    [Fact]
    public void Rotate_ShouldRejectDifferentUser()
    {
        var token = CreateToken();

        var replacement = new RefreshToken(
            Guid.NewGuid(),
            FamilyId,
            new string('B', 64),
            DateTime.UtcNow.AddDays(7));

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                replacement,
                DateTime.UtcNow));
    }

    [Fact]
    public void Rotate_ShouldRejectDifferentFamily()
    {
        var token = CreateToken();

        var replacement = new RefreshToken(
            UserId,
            Guid.NewGuid(),
            new string('B', 64),
            DateTime.UtcNow.AddDays(7));

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                replacement,
                DateTime.UtcNow));
    }

    [Fact]
    public void Rotate_ShouldRejectSameToken()
    {
        var token = CreateToken();

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                token,
                DateTime.UtcNow));
    }

    [Fact]
    public void Rotate_ShouldRejectSameTokenHash()
    {
        var token = CreateToken();

        var replacement = CreateToken();

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                replacement,
                DateTime.UtcNow));
    }

    [Fact]
    public void Rotate_ShouldRejectRevokedReplacement()
    {
        var token = CreateToken();

        var replacement = CreateReplacement();

        replacement.Revoke(DateTime.UtcNow);

        Assert.Throws<DomainException>(() =>
            token.Rotate(
                replacement,
                DateTime.UtcNow));
    }

    private static RefreshToken CreateToken()
    {
        return new RefreshToken(
            UserId,
            FamilyId,
            ValidHash,
            DateTime.UtcNow.AddDays(7));
    }

    private static RefreshToken CreateReplacement()
    {
        return new RefreshToken(
            UserId,
            FamilyId,
            new string('B', 64),
            DateTime.UtcNow.AddDays(7));
    }
}
