using NexusOps.Application.Security;

namespace NexusOps.Application.Interfaces.Security;

public interface IRefreshTokenGenerator
{
    RefreshTokenResult GenerateToken();

    string HashToken(string token);
}
