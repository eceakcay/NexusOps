using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Security;

namespace NexusOps.Infrastructure.Security;

public sealed class IdentityPasswordHasher
    : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher;

    private static readonly object UserContext = new();

    public IdentityPasswordHasher()
    {
        var options = Options.Create(
            new PasswordHasherOptions
            {
                CompatibilityMode =
                    PasswordHasherCompatibilityMode.IdentityV3,

                IterationCount = 210_000
            });

        _hasher = new PasswordHasher<object>(options);
    }

    public string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException(
                "Password cannot be empty.",
                nameof(password));
        }

        return _hasher.HashPassword(
            UserContext,
            password);
    }

    public PasswordCheckResult VerifyPassword(
        string passwordHash,
        string password)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) ||
            string.IsNullOrWhiteSpace(password))
        {
            return PasswordCheckResult.Failed;
        }

        try
        {
            var result =
                _hasher.VerifyHashedPassword(
                    UserContext,
                    passwordHash,
                    password);

            return result switch
            {
                PasswordVerificationResult.Success =>
                    PasswordCheckResult.Success,

                PasswordVerificationResult.SuccessRehashNeeded =>
                    PasswordCheckResult.SuccessRehashNeeded,

                _ => PasswordCheckResult.Failed
            };
        }
        catch (FormatException)
        {
            return PasswordCheckResult.Failed;
        }
    }
}
