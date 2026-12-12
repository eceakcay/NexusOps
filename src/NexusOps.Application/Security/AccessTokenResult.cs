namespace NexusOps.Application.Security;

public sealed record AccessTokenResult(
    string AccessToken,
    DateTime ExpiresAtUtc);
