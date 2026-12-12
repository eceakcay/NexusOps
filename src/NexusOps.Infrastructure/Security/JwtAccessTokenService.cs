using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Security;
using NexusOps.Domain.Entities;

namespace NexusOps.Infrastructure.Security;

public sealed class JwtAccessTokenService
    : IAccessTokenService
{
    private readonly JwtOptions _options;

    public JwtAccessTokenService(
        IOptions<JwtOptions> options)
    {
        _options = options.Value;

        if (!JwtOptions.HasValidSigningKey(
            _options.SigningKey))
        {
            throw new InvalidOperationException(
                "Invalid JWT signing key.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.Issuer) ||
            string.IsNullOrWhiteSpace(
                _options.Audience) ||
            _options.AccessTokenExpirationMinutes
                is < 1 or > 60)
        {
            throw new InvalidOperationException(
                "Invalid JWT configuration.");
        }
    }

    public AccessTokenResult GenerateToken(
        User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.IsActive)
        {
            throw new InvalidOperationException(
                "Cannot generate a token for an inactive user.");
        }

        var now = DateTime.UtcNow;

        var expiresAt = now.AddMinutes(
            _options.AccessTokenExpirationMinutes);

        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            new Claim(
                JwtRegisteredClaimNames.Email,
                user.Email),

            new Claim(
                "name",
                user.FullName),

            new Claim(
                "role",
                user.Role.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now)
                    .ToUnixTimeSeconds()
                    .ToString(
                        System.Globalization
                            .CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64)
        };

        var signingKey =
            new SymmetricSecurityKey(
                Convert.FromBase64String(
                    _options.SigningKey));

        var credentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken =
            new JwtSecurityTokenHandler()
                .WriteToken(token);

        return new AccessTokenResult(
            accessToken,
            token.ValidTo);
    }
}
