using NexusOps.Domain.Enums;

namespace NexusOps.Application.DTOs.Auth;

public sealed record AuthUserResponse(
    Guid Id,
    string FullName,
    string Email,
    UserRole Role);
