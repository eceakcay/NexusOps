using System.ComponentModel.DataAnnotations;

namespace NexusOps.API.Contracts.Auth;

public sealed class LoginApiRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string? Email { get; init; }

    [Required]
    [StringLength(256)]
    public string? Password { get; init; }
}
