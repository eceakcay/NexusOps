using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NexusOps.Application.Security;
using NexusOps.Infrastructure.Security;
using Xunit;

namespace NexusOps.UnitTests.Security;

public sealed class IdentityPasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    private const string ValidPassword =
        "NexusOpsTestPassword123!";

    [Fact]
    public void HashPassword_ShouldReturnNonEmptyHash()
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        Assert.False(
            string.IsNullOrWhiteSpace(hash));
    }

    [Fact]
    public void HashPassword_ShouldNotReturnPlainText()
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        Assert.NotEqual(
            ValidPassword,
            hash);

        Assert.DoesNotContain(
            ValidPassword,
            hash);
    }

    [Fact]
    public void HashPassword_ShouldGenerateDifferentHashes()
    {
        var firstHash =
            _hasher.HashPassword(ValidPassword);

        var secondHash =
            _hasher.HashPassword(ValidPassword);

        Assert.NotEqual(
            firstHash,
            secondHash);
    }

    [Fact]
    public void VerifyPassword_ShouldAcceptCorrectPassword()
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        var result =
            _hasher.VerifyPassword(
                hash,
                ValidPassword);

        Assert.Equal(
            PasswordCheckResult.Success,
            result);
    }

    [Fact]
    public void VerifyPassword_ShouldRejectWrongPassword()
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        var result =
            _hasher.VerifyPassword(
                hash,
                "WrongPassword123!");

        Assert.Equal(
            PasswordCheckResult.Failed,
            result);
    }

    [Fact]
    public void VerifyPassword_ShouldBeCaseSensitive()
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        var result =
            _hasher.VerifyPassword(
                hash,
                ValidPassword.ToLowerInvariant());

        Assert.Equal(
            PasswordCheckResult.Failed,
            result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void HashPassword_ShouldRejectEmptyPassword(
        string? password)
    {
        Assert.Throws<ArgumentException>(() =>
            _hasher.HashPassword(password!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void VerifyPassword_ShouldRejectEmptyPassword(
        string? password)
    {
        var hash =
            _hasher.HashPassword(ValidPassword);

        var result =
            _hasher.VerifyPassword(
                hash,
                password!);

        Assert.Equal(
            PasswordCheckResult.Failed,
            result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("invalid-hash")]
    [InlineData("%%%")]
    public void VerifyPassword_ShouldRejectInvalidHash(
        string? passwordHash)
    {
        var result =
            _hasher.VerifyPassword(
                passwordHash!,
                ValidPassword);

        Assert.Equal(
            PasswordCheckResult.Failed,
            result);
    }

    [Fact]
    public void VerifyPassword_ShouldVerifyDifferentSaltHashes()
    {
        var firstHash =
            _hasher.HashPassword(ValidPassword);

        var secondHash =
            _hasher.HashPassword(ValidPassword);

        Assert.Equal(
            PasswordCheckResult.Success,
            _hasher.VerifyPassword(
                firstHash,
                ValidPassword));

        Assert.Equal(
            PasswordCheckResult.Success,
            _hasher.VerifyPassword(
                secondHash,
                ValidPassword));
    }

    [Fact]
    public void VerifyPassword_ShouldRequestRehashForOlderHash()
    {
        var oldOptions = Options.Create(
            new PasswordHasherOptions
            {
                CompatibilityMode =
                    PasswordHasherCompatibilityMode.IdentityV3,

                IterationCount = 10_000
            });

        var oldHasher =
            new PasswordHasher<object>(oldOptions);

        var oldHash =
            oldHasher.HashPassword(
                new object(),
                ValidPassword);

        var result =
            _hasher.VerifyPassword(
                oldHash,
                ValidPassword);

        Assert.Equal(
            PasswordCheckResult.SuccessRehashNeeded,
            result);
    }
}
