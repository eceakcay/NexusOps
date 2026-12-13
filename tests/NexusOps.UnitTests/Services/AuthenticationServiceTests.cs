using Moq;
using NexusOps.Application.DTOs.Auth;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Security;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using Xunit;

namespace NexusOps.UnitTests.Services;

public sealed class AuthenticationServiceTests
{
    private readonly Mock<IUserRepository>
        _userRepository = new();

    private readonly Mock<IRefreshTokenRepository>
        _refreshTokenRepository = new();

    private readonly Mock<IPasswordHasher>
        _passwordHasher = new();

    private readonly Mock<IAccessTokenService>
        _accessTokenService = new();

    private readonly Mock<IRefreshTokenGenerator>
        _refreshTokenGenerator = new();

    private readonly AuthenticationService _service;

    private const string Email =
        "test@nexusops.com";

    private const string Password =
        "TestPassword123!";

    private const string PasswordHash =
        "test-password-hash";

    private static readonly string RawToken =
        new('A', 86);

    private static readonly string TokenHash =
        new('B', 64);

    private static readonly string ReplacementToken =
        new('C', 86);

    private static readonly string ReplacementHash =
        new('D', 64);

    public AuthenticationServiceTests()
    {
        _refreshTokenRepository
            .Setup(repository =>
                repository.AddAsync(
                    It.IsAny<RefreshToken>(),
                    It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _refreshTokenGenerator
            .Setup(generator =>
                generator.GenerateToken())
            .Returns(new RefreshTokenResult(
                ReplacementToken,
                ReplacementHash));

        _refreshTokenGenerator
            .Setup(generator =>
                generator.HashToken(RawToken))
            .Returns(TokenHash);

        _accessTokenService
            .Setup(service =>
                service.GenerateToken(
                    It.IsAny<User>()))
            .Returns(new AccessTokenResult(
                "test-access-token",
                DateTime.UtcNow.AddMinutes(15)));

        _service = new AuthenticationService(
            _userRepository.Object,
            _refreshTokenRepository.Object,
            _passwordHasher.Object,
            _accessTokenService.Object,
            _refreshTokenGenerator.Object,
            new TestAuthenticationTransaction(),
            new AuthenticationOptions
            {
                RefreshTokenExpirationDays = 7
            });
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithActiveUser_ShouldReturnUser()
    {
        var user = CreateUser();

        _userRepository
            .Setup(repository =>
                repository.GetByIdAsync(
                    user.Id,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result =
            await _service.GetCurrentUserAsync(user.Id);

        Assert.Equal(user.Id, result.Id);

        Assert.Equal(user.FullName, result.FullName);

        Assert.Equal(user.Email, result.Email);

        Assert.Equal(user.Role, result.Role);
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithUnknownUser_ShouldFail()
    {
        var userId = Guid.NewGuid();

        _userRepository
            .Setup(repository =>
                repository.GetByIdAsync(
                    userId,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.GetCurrentUserAsync(
                    userId));
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithInactiveUser_ShouldFail()
    {
        var user = CreateUser();

        user.Deactivate();

        _userRepository
            .Setup(repository =>
                repository.GetByIdAsync(
                    user.Id,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.GetCurrentUserAsync(
                    user.Id));
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithEmptyUserId_ShouldFail()
    {
        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.GetCurrentUserAsync(
                    Guid.Empty));

        _userRepository.Verify(
            repository =>
                repository.GetByIdAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()),
            Times.Never);
    }


    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnTokens()
    {
        var user = CreateUser();

        SetupValidLogin(user);

        var result = await _service.LoginAsync(
            new LoginRequest(Email, Password));

        Assert.Equal(
            "test-access-token",
            result.AccessToken);

        Assert.Equal(
            ReplacementToken,
            result.RefreshToken);

        Assert.Equal(
            user.Id,
            result.User.Id);

        Assert.Equal(
            user.Email,
            result.User.Email);

        Assert.Equal(
            UserRole.Viewer,
            result.User.Role);

        Assert.NotNull(user.LastLoginAt);

        _refreshTokenRepository.Verify(
            repository => repository.AddAsync(
                It.Is<RefreshToken>(token =>
                    token.UserId == user.Id &&
                    token.TokenHash == ReplacementHash),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ShouldFail()
    {
        _userRepository
            .Setup(repository =>
                repository.GetByEmailAsync(
                    Email,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _passwordHasher
            .Setup(hasher =>
                hasher.HashPassword(Password))
            .Returns("dummy-hash");

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.LoginAsync(
                    new LoginRequest(
                        Email,
                        Password)));

        _passwordHasher.Verify(
            hasher => hasher.HashPassword(Password),
            Times.Once);

        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LoginAsync_WithIncorrectPassword_ShouldFail()
    {
        var user = CreateUser();

        SetupValidLogin(user);

        _passwordHasher
            .Setup(hasher =>
                hasher.VerifyPassword(
                    PasswordHash,
                    Password))
            .Returns(PasswordCheckResult.Failed);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.LoginAsync(
                    new LoginRequest(
                        Email,
                        Password)));

        Assert.Null(user.LastLoginAt);

        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ShouldFail()
    {
        var user = CreateUser();

        user.Deactivate();

        SetupValidLogin(user);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.LoginAsync(
                    new LoginRequest(
                        Email,
                        Password)));

        Assert.Null(user.LastLoginAt);

        VerifyNoTokensGenerated();
    }

    [Theory]
    [InlineData("", Password)]
    [InlineData(Email, "")]
    [InlineData(" ", Password)]
    [InlineData(Email, " ")]
    public async Task LoginAsync_WithInvalidCredentials_ShouldFail(
        string email,
        string password)
    {
        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.LoginAsync(
                    new LoginRequest(
                        email,
                        password)));

        _userRepository.Verify(
            repository =>
                repository.GetByEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
            Times.Never);

        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LoginAsync_WhenRehashNeeded_ShouldUpdatePasswordHash()
    {
        var user = CreateUser();

        SetupValidLogin(user);

        _passwordHasher
            .Setup(hasher =>
                hasher.VerifyPassword(
                    PasswordHash,
                    Password))
            .Returns(
                PasswordCheckResult.SuccessRehashNeeded);

        _passwordHasher
            .Setup(hasher =>
                hasher.HashPassword(Password))
            .Returns("updated-password-hash");

        await _service.LoginAsync(
            new LoginRequest(Email, Password));

        Assert.Equal(
            "updated-password-hash",
            user.PasswordHash);

        _userRepository.Verify(
            repository => repository.Update(user),
            Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_WithValidToken_ShouldRotateToken()
    {
        var user = CreateUser();

        var currentToken = CreateToken(user.Id);

        SetupRefresh(user, currentToken);

        RefreshToken? replacement = null;

        _refreshTokenRepository
            .Setup(repository =>
                repository.AddAsync(
                    It.IsAny<RefreshToken>(),
                    It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>(
                (token, _) => replacement = token)
            .Returns(Task.CompletedTask);

        var result = await _service.RefreshAsync(
            new RefreshTokenRequest(RawToken));

        Assert.NotNull(replacement);

        Assert.True(currentToken.IsRevoked);

        Assert.Equal(
            replacement.Id,
            currentToken.ReplacedByTokenId);

        Assert.Equal(
            currentToken.FamilyId,
            replacement.FamilyId);

        Assert.Equal(
            ReplacementHash,
            replacement.TokenHash);

        Assert.Equal(
            ReplacementToken,
            result.RefreshToken);
    }

    [Fact]
    public async Task RefreshAsync_WithUnknownToken_ShouldFail()
    {
        _refreshTokenRepository
            .Setup(repository =>
                repository.GetByHashAsync(
                    TokenHash,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.RefreshAsync(
                    new RefreshTokenRequest(RawToken)));

        VerifyNoTokensGenerated();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-token")]
    public async Task RefreshAsync_WithInvalidTokenFormat_ShouldFail(
        string token)
    {
        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.RefreshAsync(
                    new RefreshTokenRequest(token)));

        _refreshTokenGenerator.Verify(
            generator => generator.HashToken(
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task RefreshAsync_WithRevokedToken_ShouldRevokeFamily()
    {
        var user = CreateUser();

        var original = CreateToken(user.Id);

        var replacement = new RefreshToken(
            user.Id,
            original.FamilyId,
            ReplacementHash,
            DateTime.UtcNow.AddDays(7));

        original.Rotate(
            replacement,
            DateTime.UtcNow);

        SetupRefresh(user, original);

        SetupFamily(original, replacement);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.RefreshAsync(
                    new RefreshTokenRequest(RawToken)));

        Assert.True(original.IsRevoked);

        Assert.True(replacement.IsRevoked);

        _refreshTokenRepository.Verify(
            repository =>
                repository.Update(replacement),
            Times.Once);

        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task RefreshAsync_WithInactiveUser_ShouldRevokeFamily()
    {
        var user = CreateUser();

        user.Deactivate();

        var token = CreateToken(user.Id);

        SetupRefresh(user, token);

        SetupFamily(token);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => _service.RefreshAsync(
                    new RefreshTokenRequest(RawToken)));

        Assert.True(token.IsRevoked);

        VerifyNoTokensGenerated();
    }

    [Fact]
    public async Task LogoutAsync_ShouldRevokeTokenFamily()
    {
        var user = CreateUser();

        var token = CreateToken(user.Id);

        SetupRefresh(user, token);

        SetupFamily(token);

        await _service.LogoutAsync(
            new RefreshTokenRequest(RawToken));

        Assert.True(token.IsRevoked);

        _refreshTokenRepository.Verify(
            repository => repository.Update(token),
            Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_WithUnknownToken_ShouldNotThrow()
    {
        _refreshTokenRepository
            .Setup(repository =>
                repository.GetByHashAsync(
                    TokenHash,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        await _service.LogoutAsync(
            new RefreshTokenRequest(RawToken));

        _refreshTokenRepository.Verify(
            repository => repository.Update(
                It.IsAny<RefreshToken>()),
            Times.Never);
    }

    [Fact]
    public async Task LogoutAsync_WithInvalidToken_ShouldNotThrow()
    {
        await _service.LogoutAsync(
            new RefreshTokenRequest("invalid"));

        _refreshTokenGenerator.Verify(
            generator => generator.HashToken(
                It.IsAny<string>()),
            Times.Never);
    }

    private void SetupValidLogin(User user)
    {
        _userRepository
            .Setup(repository =>
                repository.GetByEmailAsync(
                    Email,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _passwordHasher
            .Setup(hasher =>
                hasher.VerifyPassword(
                    PasswordHash,
                    Password))
            .Returns(PasswordCheckResult.Success);
    }

    private void SetupRefresh(
        User user,
        RefreshToken token)
    {
        _refreshTokenRepository
            .Setup(repository =>
                repository.GetByHashAsync(
                    TokenHash,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        _userRepository
            .Setup(repository =>
                repository.GetByIdAsync(
                    user.Id,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
    }

    private void SetupFamily(
        params RefreshToken[] tokens)
    {
        _refreshTokenRepository
            .Setup(repository =>
                repository.GetByFamilyIdAsync(
                    tokens[0].FamilyId,
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokens);
    }

    private void VerifyNoTokensGenerated()
    {
        _accessTokenService.Verify(
            service => service.GenerateToken(
                It.IsAny<User>()),
            Times.Never);

        _refreshTokenGenerator.Verify(
            generator => generator.GenerateToken(),
            Times.Never);
    }

    private static User CreateUser()
    {
        return new User(
            "Test User",
            Email,
            PasswordHash,
            UserRole.Viewer);
    }

    private static RefreshToken CreateToken(
        Guid userId)
    {
        return new RefreshToken(
            userId,
            Guid.NewGuid(),
            TokenHash,
            DateTime.UtcNow.AddDays(7));
    }

    private sealed class TestAuthenticationTransaction
        : IAuthenticationTransaction
    {
        public Task<T> ExecuteAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken = default)
        {
            return operation(cancellationToken);
        }
    }
}
