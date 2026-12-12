using NexusOps.Application.Security;
using NexusOps.Domain.Entities;

namespace NexusOps.Application.Interfaces.Security;

public interface IAccessTokenService
{
    AccessTokenResult GenerateToken(User user);
}
