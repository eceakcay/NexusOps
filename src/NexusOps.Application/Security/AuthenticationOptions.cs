namespace NexusOps.Application.Security;

public sealed class AuthenticationOptions
{
    public int RefreshTokenExpirationDays
    {
        get;
        set;
    } = 7;
}
