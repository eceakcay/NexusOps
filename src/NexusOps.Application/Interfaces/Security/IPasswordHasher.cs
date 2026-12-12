using NexusOps.Application.Security;

namespace NexusOps.Application.Interfaces.Security;

public interface IPasswordHasher
{
    string HashPassword(string password);

    PasswordCheckResult VerifyPassword(
        string passwordHash,
        string password);
}
