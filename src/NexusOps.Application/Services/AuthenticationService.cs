using NexusOps.Application.DTOs.Auth;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Security;
using NexusOps.Domain.Entities;

namespace NexusOps.Application.Services;

public sealed class AuthenticationService
    : IAuthenticationService
{
    private readonly IUserRepository _userRepository;

    private readonly IRefreshTokenRepository
        _refreshTokenRepository;

    private readonly IPasswordHasher _passwordHasher;

    private readonly IAccessTokenService
        _accessTokenService;

    private readonly IRefreshTokenGenerator
        _refreshTokenGenerator;

    private readonly IAuthenticationTransaction
        _transaction;

    private readonly AuthenticationOptions _options;

    public AuthenticationService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        IAccessTokenService accessTokenService,
        IRefreshTokenGenerator refreshTokenGenerator,
        IAuthenticationTransaction transaction,
        AuthenticationOptions options)
    {
        _userRepository = userRepository;

        _refreshTokenRepository =
            refreshTokenRepository;

        _passwordHasher = passwordHasher;

        _accessTokenService = accessTokenService;

        _refreshTokenGenerator =
            refreshTokenGenerator;

        _transaction = transaction;

        _options = options;

        if (_options.RefreshTokenExpirationDays
            is < 1 or > 30)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "Invalid refresh token expiration.");
        }
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Email.Length > 254 ||
            request.Password.Length > 256)
        {
            throw new AuthenticationFailedException();
        }

        var response =
            await _transaction.ExecuteAsync<AuthResponse?>(
                async ct =>
                {
                    var user = await _userRepository
                        .GetByEmailAsync(
                            request.Email,
                            ct);

                    if (user is null)
                    {
                        // Perform comparable password hashing
                        // work even when the account is unknown.
                        _passwordHasher.HashPassword(
                            request.Password);

                        return null;
                    }

                    var passwordResult =
                        _passwordHasher.VerifyPassword(
                            user.PasswordHash,
                            request.Password);

                    if (!user.IsActive ||
                        passwordResult ==
                            PasswordCheckResult.Failed)
                    {
                        return null;
                    }

                    if (passwordResult ==
                        PasswordCheckResult.SuccessRehashNeeded)
                    {
                        var newHash =
                            _passwordHasher.HashPassword(
                                request.Password);

                        user.ChangePasswordHash(newHash);
                    }

                    user.RecordLogin();

                    _userRepository.Update(user);

                    return await CreateSessionAsync(
                        user,
                        Guid.NewGuid(),
                        ct);
                },
                cancellationToken);

        return response
            ?? throw new AuthenticationFailedException();
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsValidRefreshToken(request.RefreshToken))
        {
            throw new AuthenticationFailedException();
        }

        var tokenHash =
            _refreshTokenGenerator.HashToken(
                request.RefreshToken);

        var response =
            await _transaction.ExecuteAsync<AuthResponse?>(
                async ct =>
                {
                    var currentToken =
                        await _refreshTokenRepository
                            .GetByHashAsync(
                                tokenHash,
                                ct);

                    if (currentToken is null)
                    {
                        return null;
                    }

                    var now = DateTime.UtcNow;

                    // Reuse detection
                    if (currentToken.IsRevoked)
                    {
                        await RevokeFamilyAsync(
                            currentToken.FamilyId,
                            now,
                            ct);

                        return null;
                    }

                    if (currentToken.IsExpired(now))
                    {
                        return null;
                    }

                    var user = await _userRepository
                        .GetByIdAsync(
                            currentToken.UserId,
                            ct);

                    if (user is null || !user.IsActive)
                    {
                        await RevokeFamilyAsync(
                            currentToken.FamilyId,
                            now,
                            ct);

                        return null;
                    }

                    var generated =
                        _refreshTokenGenerator
                            .GenerateToken();

                    var replacement = new RefreshToken(
                        user.Id,
                        currentToken.FamilyId,
                        generated.TokenHash,
                        now.AddDays(
                            _options
                                .RefreshTokenExpirationDays));

                    await _refreshTokenRepository
                        .AddAsync(replacement, ct);

                    currentToken.Rotate(
                        replacement,
                        now);

                    _refreshTokenRepository.Update(
                        currentToken);

                    var accessToken =
                        _accessTokenService
                            .GenerateToken(user);

                    return CreateResponse(
                        user,
                        accessToken,
                        generated.Token,
                        replacement.ExpiresAtUtc);
                },
                cancellationToken);

        // Throw only after the transaction commits.
        // Reuse detection must persist revocation.
        return response
            ?? throw new AuthenticationFailedException();
    }

    public async Task LogoutAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsValidRefreshToken(request.RefreshToken))
        {
            return;
        }

        var tokenHash =
            _refreshTokenGenerator.HashToken(
                request.RefreshToken);

        await _transaction.ExecuteAsync(
            async ct =>
            {
                var token =
                    await _refreshTokenRepository
                        .GetByHashAsync(
                            tokenHash,
                            ct);

                if (token is null)
                {
                    return false;
                }

                await RevokeFamilyAsync(
                    token.FamilyId,
                    DateTime.UtcNow,
                    ct);

                return true;
            },
            cancellationToken);
    }

    public async Task<AuthUserResponse> GetCurrentUserAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new AuthenticationFailedException();
        }

        var user = await _userRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException();
        }

        return new AuthUserResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role);
    }

    private async Task<AuthResponse>
        CreateSessionAsync(
            User user,
            Guid familyId,
            CancellationToken cancellationToken)
    {
        var generated =
            _refreshTokenGenerator.GenerateToken();

        var refreshToken = new RefreshToken(
            user.Id,
            familyId,
            generated.TokenHash,
            DateTime.UtcNow.AddDays(
                _options.RefreshTokenExpirationDays));

        await _refreshTokenRepository.AddAsync(
            refreshToken,
            cancellationToken);

        var accessToken =
            _accessTokenService.GenerateToken(user);

        return CreateResponse(
            user,
            accessToken,
            generated.Token,
            refreshToken.ExpiresAtUtc);
    }

    private async Task RevokeFamilyAsync(
        Guid familyId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var tokens =
            await _refreshTokenRepository
                .GetByFamilyIdAsync(
                    familyId,
                    cancellationToken);

        foreach (var token in tokens)
        {
            if (token.IsRevoked)
            {
                continue;
            }

            token.Revoke(utcNow);

            _refreshTokenRepository.Update(token);
        }
    }

    private static AuthResponse CreateResponse(
        User user,
        AccessTokenResult accessToken,
        string refreshToken,
        DateTime refreshTokenExpiresAtUtc)
    {
        return new AuthResponse(
            accessToken.AccessToken,
            accessToken.ExpiresAtUtc,
            refreshToken,
            refreshTokenExpiresAtUtc,
            new AuthUserResponse(
                user.Id,
                user.FullName,
                user.Email,
                user.Role));
    }

    private static bool IsValidRefreshToken(
        string? token)
    {
        return token is { Length: 86 } &&
            token.All(character =>
                char.IsAsciiLetterOrDigit(character) ||
                character == '-' ||
                character == '_');
    }
}
