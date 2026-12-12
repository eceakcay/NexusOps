namespace NexusOps.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } =
        "NexusOps";

    public string Audience { get; set; } =
        "NexusOps.Client";

    public string SigningKey { get; set; } =
        string.Empty;

    public int AccessTokenExpirationMinutes
    {
        get;
        set;
    } = 15;

    public int ClockSkewSeconds
    {
        get;
        set;
    } = 30;

    public int RefreshTokenExpirationDays
    {
        get;
        set;
    } = 7;

    public static bool HasValidSigningKey(
        string? signingKey)
    {
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            return false;
        }

        try
        {
            return Convert
                .FromBase64String(signingKey)
                .Length >= 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
