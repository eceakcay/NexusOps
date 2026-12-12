using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Security;
using Xunit;

namespace NexusOps.UnitTests.Security;

public sealed class JwtAccessTokenServiceTests
{
    private readonly JwtOptions _options = new()
    {
        Issuer = "NexusOps.Tests",

        Audience = "NexusOps.TestClient",

        SigningKey = Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(32)),

        AccessTokenExpirationMinutes = 15,

        ClockSkewSeconds = 0
    };

    [Fact]
    public void GenerateToken_ShouldReturnAccessToken()
    {
        var service = CreateService();

        var result =
            service.GenerateToken(CreateUser());

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.AccessToken));

        Assert.Equal(
            3,
            result.AccessToken.Split('.').Length);
    }

    [Fact]
    public void GenerateToken_ShouldContainUserClaims()
    {
        var user = CreateUser(UserRole.Admin);

        var result =
            CreateService().GenerateToken(user);

        var token = ReadToken(result.AccessToken);

        Assert.Contains(token.Claims, claim =>
            claim.Type == "sub" &&
            claim.Value == user.Id.ToString());

        Assert.Contains(token.Claims, claim =>
            claim.Type == "email" &&
            claim.Value == user.Email);

        Assert.Contains(token.Claims, claim =>
            claim.Type == "name" &&
            claim.Value == user.FullName);

        Assert.Contains(token.Claims, claim =>
            claim.Type == "role" &&
            claim.Value == "Admin");
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Operator)]
    [InlineData(UserRole.Viewer)]
    public void GenerateToken_ShouldContainCorrectRole(
        UserRole role)
    {
        var user = CreateUser(role);

        var result =
            CreateService().GenerateToken(user);

        var token = ReadToken(result.AccessToken);

        Assert.Contains(token.Claims, claim =>
            claim.Type == "role" &&
            claim.Value == role.ToString());
    }

    [Fact]
    public void GenerateToken_ShouldContainIssuerAndAudience()
    {
        var result =
            CreateService().GenerateToken(
                CreateUser());

        var token = ReadToken(result.AccessToken);

        Assert.Equal(
            _options.Issuer,
            token.Issuer);

        Assert.Contains(
            _options.Audience,
            token.Audiences);
    }

    [Fact]
    public void GenerateToken_ShouldExpireAfterConfiguredLifetime()
    {
        var before = DateTime.UtcNow;

        var result =
            CreateService().GenerateToken(
                CreateUser());

        var after = DateTime.UtcNow;

        Assert.InRange(
            result.ExpiresAtUtc,
            before.AddMinutes(15).AddSeconds(-1),
            after.AddMinutes(15));

        var token = ReadToken(result.AccessToken);

        Assert.Equal(
            result.ExpiresAtUtc,
            token.ValidTo);
    }

    [Fact]
    public void GenerateToken_ShouldUseHmacSha256()
    {
        var result =
            CreateService().GenerateToken(
                CreateUser());

        var token = ReadToken(result.AccessToken);

        Assert.Equal(
            SecurityAlgorithms.HmacSha256,
            token.Header.Alg);
    }

    [Fact]
    public void GenerateToken_ShouldGenerateUniqueTokenIds()
    {
        var service = CreateService();

        var user = CreateUser();

        var first = ReadToken(
            service.GenerateToken(user).AccessToken);

        var second = ReadToken(
            service.GenerateToken(user).AccessToken);

        Assert.False(
            string.IsNullOrWhiteSpace(first.Id));

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void GenerateToken_ShouldNotContainPasswordHash()
    {
        var user = CreateUser();

        var result =
            CreateService().GenerateToken(user);

        var token = ReadToken(result.AccessToken);

        Assert.DoesNotContain(
            user.PasswordHash,
            token.Payload.SerializeToJson());
    }

    [Fact]
    public void GenerateToken_ShouldRejectInactiveUser()
    {
        var user = CreateUser();

        user.Deactivate();

        Assert.Throws<InvalidOperationException>(
            () => CreateService()
                .GenerateToken(user));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-base64")]
    [InlineData("YWJj")]
    public void Constructor_ShouldRejectInvalidSigningKey(
        string signingKey)
    {
        _options.SigningKey = signingKey;

        Assert.Throws<InvalidOperationException>(
            () => CreateService());
    }

    [Fact]
    public void GeneratedToken_ShouldPassSignatureValidation()
    {
        var user = CreateUser(UserRole.Operator);

        var result =
            CreateService().GenerateToken(user);

        var handler =
            new JwtSecurityTokenHandler
            {
                MapInboundClaims = false
            };

        var principal = handler.ValidateToken(
            result.AccessToken,
            CreateValidationParameters(
                _options.SigningKey),
            out _);

        Assert.True(
            principal.Identity?.IsAuthenticated);

        Assert.True(
            principal.IsInRole("Operator"));

        Assert.Equal(
            user.Id.ToString(),
            principal.FindFirst("sub")?.Value);
    }

    [Fact]
    public void GeneratedToken_ShouldRejectIncorrectSigningKey()
    {
        var result =
            CreateService().GenerateToken(
                CreateUser());

        var incorrectKey =
            Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(32));

        var handler =
            new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(
            () => handler.ValidateToken(
                result.AccessToken,
                CreateValidationParameters(
                    incorrectKey),
                out _));
    }

    [Fact]
    public void GeneratedToken_ShouldRejectIncorrectAudience()
    {
        var result =
            CreateService().GenerateToken(
                CreateUser());

        var parameters =
            CreateValidationParameters(
                _options.SigningKey);

        parameters.ValidAudience =
            "IncorrectAudience";

        var handler =
            new JwtSecurityTokenHandler();

        Assert.Throws<SecurityTokenInvalidAudienceException>(
            () => handler.ValidateToken(
                result.AccessToken,
                parameters,
                out _));
    }

    [Fact]
    public void GeneratedToken_ShouldRejectIncorrectIssuer()
    {
        var result =
            CreateService().GenerateToken(
                CreateUser());

        var parameters =
            CreateValidationParameters(
                _options.SigningKey);

        parameters.ValidIssuer =
            "IncorrectIssuer";

        var handler =
            new JwtSecurityTokenHandler();

        Assert.Throws<SecurityTokenInvalidIssuerException>(
            () => handler.ValidateToken(
                result.AccessToken,
                parameters,
                out _));
    }

    private JwtAccessTokenService CreateService()
    {
        return new JwtAccessTokenService(
            Options.Create(_options));
    }

    private static User CreateUser(
        UserRole role = UserRole.Viewer)
    {
        return new User(
            "NexusOps Test User",
            "test@nexusops.com",
            "test-password-hash",
            role);
    }

    private static JwtSecurityToken ReadToken(
        string accessToken)
    {
        return new JwtSecurityTokenHandler()
            .ReadJwtToken(accessToken);
    }

    private TokenValidationParameters
        CreateValidationParameters(
            string signingKey)
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,

            ValidIssuer = _options.Issuer,

            ValidateAudience = true,

            ValidAudience = _options.Audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,

            RequireSignedTokens = true,

            RequireExpirationTime = true,

            IssuerSigningKey =
                new SymmetricSecurityKey(
                    Convert.FromBase64String(signingKey)),

            ValidAlgorithms = new[]
            {
                SecurityAlgorithms.HmacSha256
            },

            ClockSkew = TimeSpan.Zero,

            NameClaimType = "name",

            RoleClaimType = "role"
        };
    }
}
