using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexusOps.Application.DTOs.Auth;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Application.Security;
using NexusOps.Application.Services;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.Infrastructure.Security;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Services;

public sealed class AuthenticationServiceTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    private readonly IdentityPasswordHasher
        _passwordHasher = new();

    private readonly RefreshTokenGenerator
        _refreshTokenGenerator = new();

    private const string Password =
        "NexusOpsTest123!";

    private readonly JwtOptions _jwtOptions = new()
    {
        Issuer = "NexusOps.Tests",

        Audience = "NexusOps.TestClient",

        SigningKey = Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(32)),

        AccessTokenExpirationMinutes = 15,

        RefreshTokenExpirationDays = 7,

        ClockSkewSeconds = 0
    };

    public AuthenticationServiceTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task LoginAsync_ShouldPersistSessionAndLastLogin()
    {
        var user = await CreateUserAsync();

        var result = await LoginAsync(user);

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.AccessToken));

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.RefreshToken));

        Assert.Equal(user.Id, result.User.Id);

        await using var context =
            _fixture.CreateDbContext();

        var persistedUser =
            await context.Users.SingleAsync(
                item => item.Id == user.Id);

        var tokens = await context.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync();

        var token = Assert.Single(tokens);

        Assert.NotNull(persistedUser.LastLoginAt);

        Assert.Equal(
            _refreshTokenGenerator.HashToken(
                result.RefreshToken),
            token.TokenHash);

        Assert.NotEqual(
            result.RefreshToken,
            token.TokenHash);

        Assert.True(
            token.IsActive(DateTime.UtcNow));
    }

    [Fact]
    public async Task LoginAsync_WithIncorrectPassword_ShouldNotCreateSession()
    {
        var user = await CreateUserAsync();

        await using (var context =
            _fixture.CreateDbContext())
        {
            var service = CreateService(context);

            await Assert.ThrowsAsync<
                AuthenticationFailedException>(
                    () => service.LoginAsync(
                        new LoginRequest(
                            user.Email,
                            "incorrect-password")));
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var tokens =
            await verificationContext.RefreshTokens
                .Where(token =>
                    token.UserId == user.Id)
                .ToListAsync();

        Assert.Empty(tokens);

        var persistedUser =
            await verificationContext.Users
                .SingleAsync(item =>
                    item.Id == user.Id);

        Assert.Null(persistedUser.LastLoginAt);
    }

    [Fact]
    public async Task RefreshAsync_ShouldPersistAtomicRotation()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        var refreshed = await RefreshAsync(
            login.RefreshToken);

        Assert.NotEqual(
            login.RefreshToken,
            refreshed.RefreshToken);

        Assert.NotEqual(
            login.AccessToken,
            refreshed.AccessToken);

        await using var context =
            _fixture.CreateDbContext();

        var originalHash =
            _refreshTokenGenerator.HashToken(
                login.RefreshToken);

        var replacementHash =
            _refreshTokenGenerator.HashToken(
                refreshed.RefreshToken);

        var original =
            await context.RefreshTokens.SingleAsync(
                token =>
                    token.TokenHash == originalHash);

        var replacement =
            await context.RefreshTokens.SingleAsync(
                token =>
                    token.TokenHash == replacementHash);

        Assert.True(original.IsRevoked);

        Assert.Equal(
            replacement.Id,
            original.ReplacedByTokenId);

        Assert.Equal(
            original.FamilyId,
            replacement.FamilyId);

        Assert.True(
            replacement.IsActive(DateTime.UtcNow));
    }

    [Fact]
    public async Task RefreshAsync_WithReusedToken_ShouldPersistFamilyRevocation()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        var refreshed = await RefreshAsync(
            login.RefreshToken);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    login.RefreshToken));

        await using var context =
            _fixture.CreateDbContext();

        var tokens = await context.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);

        Assert.All(tokens, token =>
            Assert.True(token.IsRevoked));

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    refreshed.RefreshToken));
    }

    [Fact]
    public async Task LogoutAsync_ShouldPersistFamilyRevocation()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        var refreshed = await RefreshAsync(
            login.RefreshToken);

        await LogoutAsync(
            refreshed.RefreshToken);

        await using var context =
            _fixture.CreateDbContext();

        var tokens = await context.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);

        Assert.All(tokens, token =>
            Assert.True(token.IsRevoked));

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    refreshed.RefreshToken));
    }

    [Fact]
    public async Task LogoutAsync_ShouldNotRevokeOtherSessions()
    {
        var user = await CreateUserAsync();

        var firstSession = await LoginAsync(user);

        var secondSession = await LoginAsync(user);

        await LogoutAsync(
            firstSession.RefreshToken);

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    firstSession.RefreshToken));

        var refreshed = await RefreshAsync(
            secondSession.RefreshToken);

        Assert.False(
            string.IsNullOrWhiteSpace(
                refreshed.AccessToken));
    }

    [Fact]
    public async Task RefreshAsync_WithExpiredToken_ShouldFail()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        var hash = _refreshTokenGenerator.HashToken(
            login.RefreshToken);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var expiredAt =
                DateTime.UtcNow.AddMinutes(-1);

            await context.RefreshTokens
                .Where(token =>
                    token.TokenHash == hash)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        token => token.ExpiresAtUtc,
                        expiredAt));
        }

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    login.RefreshToken));

        await using var verificationContext =
            _fixture.CreateDbContext();

        var tokens =
            await verificationContext.RefreshTokens
                .Where(token =>
                    token.UserId == user.Id)
                .ToListAsync();

        Assert.Single(tokens);
    }

    [Fact]
    public async Task RefreshAsync_WithDeactivatedUser_ShouldRevokeSession()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var existingUser =
                await context.Users.SingleAsync(
                    item => item.Id == user.Id);

            existingUser.Deactivate();

            await context.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    login.RefreshToken));

        await using var verificationContext =
            _fixture.CreateDbContext();

        var token =
            await verificationContext.RefreshTokens
                .SingleAsync(item =>
                    item.UserId == user.Id);

        Assert.True(token.IsRevoked);
    }

    [Fact]
    public async Task RefreshAsync_WithConcurrentRequests_ShouldRevokeCompromisedFamily()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        var startSignal =
            new TaskCompletionSource<bool>(
                TaskCreationOptions
                    .RunContinuationsAsynchronously);

        async Task<AuthResponse?> AttemptRefreshAsync()
        {
            await startSignal.Task;

            try
            {
                return await RefreshAsync(
                    login.RefreshToken);
            }
            catch (AuthenticationFailedException)
            {
                return null;
            }
        }

        var firstRequest = AttemptRefreshAsync();

        var secondRequest = AttemptRefreshAsync();

        startSignal.SetResult(true);

        var results = await Task.WhenAll(
            firstRequest,
            secondRequest);

        Assert.Single(
            results,
            result => result is not null);

        Assert.Single(
            results,
            result => result is null);

        await using var context =
            _fixture.CreateDbContext();

        var tokens = await context.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);

        Assert.All(tokens, token =>
            Assert.True(token.IsRevoked));

        var successfulResponse =
            Assert.Single(
                results.OfType<AuthResponse>());

        await Assert.ThrowsAsync<
            AuthenticationFailedException>(
                () => RefreshAsync(
                    successfulResponse.RefreshToken));
    }

    [Fact]
    public async Task LoginAsync_WhenTokenGenerationFails_ShouldRollbackChanges()
    {
        var user = await CreateUserAsync();

        await using (var context =
            _fixture.CreateDbContext())
        {
            var service = CreateService(
                context,
                new FailingAccessTokenService());

            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => service.LoginAsync(
                        new LoginRequest(
                            user.Email,
                            Password)));
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var persistedUser =
            await verificationContext.Users
                .SingleAsync(item =>
                    item.Id == user.Id);

        var tokens =
            await verificationContext.RefreshTokens
                .Where(token =>
                    token.UserId == user.Id)
                .ToListAsync();

        Assert.Null(persistedUser.LastLoginAt);

        Assert.Empty(tokens);
    }

    [Fact]
    public async Task RefreshAsync_WhenTokenGenerationFails_ShouldPreserveOriginalSession()
    {
        var user = await CreateUserAsync();

        var login = await LoginAsync(user);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var service = CreateService(
                context,
                new FailingAccessTokenService());

            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => service.RefreshAsync(
                        new RefreshTokenRequest(
                            login.RefreshToken)));
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var tokens =
            await verificationContext.RefreshTokens
                .Where(token =>
                    token.UserId == user.Id)
                .ToListAsync();

        var original = Assert.Single(tokens);

        Assert.False(original.IsRevoked);

        Assert.Null(original.ReplacedByTokenId);

        Assert.True(
            original.IsActive(DateTime.UtcNow));

        var refreshed = await RefreshAsync(
            login.RefreshToken);

        Assert.NotEqual(
            login.RefreshToken,
            refreshed.RefreshToken);
    }

    [Fact]
    public async Task AuthenticationTransaction_WhenOperationThrows_ShouldRollbackSavedChanges()
    {
        var user = await CreateUserAsync();

        await using (var context =
            _fixture.CreateDbContext())
        {
            var transaction =
                new AuthenticationTransaction(context);

            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () => transaction.ExecuteAsync<bool>(
                        async ct =>
                        {
                            var existingUser =
                                await context.Users
                                    .SingleAsync(
                                        item =>
                                            item.Id == user.Id,
                                        ct);

                            existingUser.RecordLogin();

                            await context.SaveChangesAsync(ct);

                            throw new InvalidOperationException(
                                "Simulated transaction failure.");
                        }));
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var persistedUser =
            await verificationContext.Users
                .SingleAsync(item =>
                    item.Id == user.Id);

        Assert.Null(persistedUser.LastLoginAt);
    }

    private AuthenticationService CreateService(
        NexusOpsDbContext context,
        IAccessTokenService? accessTokenService = null)
    {
        return new AuthenticationService(
            new UserRepository(context),
            new RefreshTokenRepository(context),
            _passwordHasher,
            accessTokenService ??
                new JwtAccessTokenService(
                    Options.Create(_jwtOptions)),
            _refreshTokenGenerator,
            new AuthenticationTransaction(context),
            new AuthenticationOptions
            {
                RefreshTokenExpirationDays = 7
            });
    }

    private async Task<User> CreateUserAsync()
    {
        var user = new User(
            $"Test User {Guid.NewGuid():N}",
            $"{Guid.NewGuid():N}@nexusops.com",
            _passwordHasher.HashPassword(Password),
            UserRole.Operator);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        await repository.AddAsync(user);

        await context.SaveChangesAsync();

        return user;
    }

    private async Task<AuthResponse> LoginAsync(
        User user)
    {
        await using var context =
            _fixture.CreateDbContext();

        var service = CreateService(context);

        return await service.LoginAsync(
            new LoginRequest(
                user.Email,
                Password));
    }

    private async Task<AuthResponse> RefreshAsync(
        string refreshToken)
    {
        await using var context =
            _fixture.CreateDbContext();

        var service = CreateService(context);

        return await service.RefreshAsync(
            new RefreshTokenRequest(refreshToken));
    }

    private async Task LogoutAsync(
        string refreshToken)
    {
        await using var context =
            _fixture.CreateDbContext();

        var service = CreateService(context);

        await service.LogoutAsync(
            new RefreshTokenRequest(refreshToken));
    }

    private sealed class FailingAccessTokenService
        : IAccessTokenService
    {
        public AccessTokenResult GenerateToken(User user)
        {
            throw new InvalidOperationException(
                "Simulated access token generation failure.");
        }
    }
}
