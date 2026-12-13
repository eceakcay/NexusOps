using System.ComponentModel.DataAnnotations;

namespace NexusOps.API.Contracts.Auth;

public sealed class RefreshTokenApiRequest
{
    [Required]
    [StringLength(86, MinimumLength = 86)]
    [RegularExpression("^[A-Za-z0-9_-]+$")]
    public string? RefreshToken { get; init; }
}
