using System.Security.Cryptography;
using System.Text;
using NexusOps.Infrastructure.Security;
using Xunit;

namespace NexusOps.UnitTests.Security;

public sealed class RefreshTokenGeneratorTests
{
    private readonly RefreshTokenGenerator
        _generator = new();

    [Fact]
    public void GenerateToken_ShouldReturnTokenAndHash()
    {
        var result = _generator.GenerateToken();

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.Token));

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.TokenHash));
    }

    [Fact]
    public void GenerateToken_ShouldGenerateCorrectLength()
    {
        var result = _generator.GenerateToken();

        Assert.Equal(
            86,
            result.Token.Length);

        Assert.Equal(
            64,
            result.TokenHash.Length);
    }

    [Fact]
    public void GenerateToken_ShouldUseBase64UrlFormat()
    {
        var result = _generator.GenerateToken();

        Assert.Matches(
            "^[A-Za-z0-9_-]+$",
            result.Token);
    }

    [Fact]
    public void GenerateToken_ShouldContain512Bits()
    {
        var result = _generator.GenerateToken();

        var base64 = result.Token
            .Replace('-', '+')
            .Replace('_', '/');

        var padding =
            (4 - base64.Length % 4) % 4;

        base64 += new string('=', padding);

        var bytes =
            Convert.FromBase64String(base64);

        Assert.Equal(64, bytes.Length);
    }

    [Fact]
    public void GenerateToken_ShouldGenerateDifferentTokens()
    {
        var first = _generator.GenerateToken();

        var second = _generator.GenerateToken();

        Assert.NotEqual(
            first.Token,
            second.Token);

        Assert.NotEqual(
            first.TokenHash,
            second.TokenHash);
    }

    [Fact]
    public void GenerateToken_HashShouldMatchGeneratedToken()
    {
        var result = _generator.GenerateToken();

        var calculatedHash =
            _generator.HashToken(result.Token);

        Assert.Equal(
            result.TokenHash,
            calculatedHash);
    }

    [Fact]
    public void HashToken_ShouldReturnDeterministicHash()
    {
        const string token =
            "test-refresh-token";

        var first =
            _generator.HashToken(token);

        var second =
            _generator.HashToken(token);

        Assert.Equal(first, second);
    }

    [Fact]
    public void HashToken_ShouldUseSha256()
    {
        const string token =
            "test-refresh-token";

        var expected =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

        var result =
            _generator.HashToken(token);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void HashToken_ShouldBeCaseSensitive()
    {
        var first =
            _generator.HashToken("TestToken");

        var second =
            _generator.HashToken("testtoken");

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void HashToken_ShouldRejectEmptyToken(
        string? token)
    {
        Assert.Throws<ArgumentException>(() =>
            _generator.HashToken(token!));
    }
}
