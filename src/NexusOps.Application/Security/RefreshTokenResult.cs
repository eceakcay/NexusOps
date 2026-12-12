namespace NexusOps.Application.Security;

public sealed record RefreshTokenResult(
    string Token,
    string TokenHash);
