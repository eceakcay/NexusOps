using System.Security.Cryptography;
using System.Text;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Security;

namespace NexusOps.Infrastructure.Security;

public sealed class RefreshTokenGenerator
    : IRefreshTokenGenerator
{
    private const int TokenSizeInBytes = 64;

    public RefreshTokenResult GenerateToken()
    {
        var randomBytes =
            RandomNumberGenerator.GetBytes(
                TokenSizeInBytes);

        var token =
            Convert.ToBase64String(randomBytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        var tokenHash = HashToken(token);

        return new RefreshTokenResult(
            token,
            tokenHash);
    }

    public string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException(
                "Refresh token cannot be empty.",
                nameof(token));
        }

        var tokenBytes =
            Encoding.UTF8.GetBytes(token);

        var hashBytes =
            SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
