using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusOps.API.Contracts.Auth;
using NexusOps.Application.DTOs.Auth;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Services;

namespace NexusOps.API.Controllers;

[ApiController]
[Authorize]
[Route("api/auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService
        _authenticationService;

    public AuthController(
        IAuthenticationService authenticationService)
    {
        _authenticationService =
            authenticationService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(
        typeof(AuthResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginApiRequest request,
        CancellationToken cancellationToken)
    {
        var applicationRequest = new LoginRequest(
            request.Email!,
            request.Password!);

        var response =
            await _authenticationService.LoginAsync(
                applicationRequest,
                cancellationToken);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(
        typeof(AuthResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenApiRequest request,
        CancellationToken cancellationToken)
    {
        var applicationRequest =
            new RefreshTokenRequest(
                request.RefreshToken!);

        var response =
            await _authenticationService.RefreshAsync(
                applicationRequest,
                cancellationToken);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(
        StatusCodes.Status204NoContent)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenApiRequest request,
        CancellationToken cancellationToken)
    {
        var applicationRequest =
            new RefreshTokenRequest(
                request.RefreshToken!);

        await _authenticationService.LogoutAsync(
            applicationRequest,
            cancellationToken);

        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType(
        typeof(AuthUserResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserResponse>> Me(
        CancellationToken cancellationToken)
    {
        var subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out var userId) ||
            userId == Guid.Empty)
        {
            throw new AuthenticationFailedException();
        }

        var response =
            await _authenticationService
                .GetCurrentUserAsync(
                    userId,
                    cancellationToken);

        return Ok(response);
    }
}
