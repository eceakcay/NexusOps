namespace NexusOps.Application.DTOs.Auth;

public sealed record LoginRequest(
    string Email,
    string Password);
