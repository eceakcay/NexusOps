using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.Infrastructure.Security;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Repositories;

public sealed class RefreshTokenRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    private readonly RefreshTokenGenerator
        _generator = new();

    public RefreshTokenRepositoryTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistRefreshToken()
    {
        var user = await CreateUserAsync();

        var token = CreateToken(user.Id);

        await SeedTokenAsync(token);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        var result =
            await repository.GetByHashAsync(
                token.TokenHash);

        Assert.NotNull(result);

        Assert.Equal(token.Id, result.Id);

        Assert.Equal(user.Id, result.UserId);

        Assert.Equal(
            token.FamilyId,
            result.FamilyId);

        Assert.Equal(
            token.TokenHash,
            result.TokenHash);

        Assert.False(result.IsRevoked);

        Assert.Null(result.ReplacedByTokenId);
    }

    [Fact]
    public async Task GetByHashAsync_ShouldNormalizeHash()
    {
        var user = await CreateUserAsync();

        var token = CreateToken(user.Id);

        await SeedTokenAsync(token);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        var result =
            await repository.GetByHashAsync(
                token.TokenHash.ToLowerInvariant());

        Assert.NotNull(result);

        Assert.Equal(token.Id, result.Id);
    }

    [Fact]
    public async Task GetByHashAsync_ShouldReturnNullForUnknownHash()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        var result =
            await repository.GetByHashAsync(
                _generator.GenerateToken().TokenHash);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByFamilyIdAsync_ShouldReturnMatchingFamily()
    {
        var user = await CreateUserAsync();

        var familyId = Guid.NewGuid();

        var first = CreateToken(
            user.Id,
            familyId);

        var second = CreateToken(
            user.Id,
            familyId);

        var unrelated = CreateToken(user.Id);

        await SeedTokenAsync(first);

        await SeedTokenAsync(second);

        await SeedTokenAsync(unrelated);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        var results =
            await repository.GetByFamilyIdAsync(
                familyId);

        Assert.Equal(2, results.Count);

        Assert.Contains(
            results,
            token => token.Id == first.Id);

        Assert.Contains(
            results,
            token => token.Id == second.Id);

        Assert.DoesNotContain(
            results,
            token => token.Id == unrelated.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnMatchingUser()
    {
        var firstUser = await CreateUserAsync();

        var secondUser = await CreateUserAsync();

        var first = CreateToken(firstUser.Id);

        var second = CreateToken(firstUser.Id);

        var unrelated = CreateToken(secondUser.Id);

        await SeedTokenAsync(first);

        await SeedTokenAsync(second);

        await SeedTokenAsync(unrelated);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        var results =
            await repository.GetByUserIdAsync(
                firstUser.Id);

        Assert.Equal(2, results.Count);

        Assert.All(results, token =>
            Assert.Equal(
                firstUser.Id,
                token.UserId));
    }

    [Fact]
    public async Task AddAsync_ShouldRejectDuplicateTokenHash()
    {
        var user = await CreateUserAsync();

        var first = CreateToken(user.Id);

        await SeedTokenAsync(first);

        var duplicate = new RefreshToken(
            user.Id,
            Guid.NewGuid(),
            first.TokenHash,
            DateTime.UtcNow.AddDays(7));

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        await repository.AddAsync(duplicate);

        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgresException.SqlState);

        Assert.Equal(
            "IX_RefreshTokens_TokenHash",
            postgresException.ConstraintName);
    }

    [Fact]
    public async Task AddAsync_ShouldRejectUnknownUser()
    {
        var token = CreateToken(Guid.NewGuid());

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        await repository.AddAsync(token);

        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgresException.SqlState);
    }

    [Fact]
    public async Task Revoke_ShouldPersistRevocation()
    {
        var user = await CreateUserAsync();

        var token = CreateToken(user.Id);

        await SeedTokenAsync(token);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var repository =
                new RefreshTokenRepository(context);

            var existing =
                await repository.GetByHashAsync(
                    token.TokenHash);

            Assert.NotNull(existing);

            existing.Revoke(DateTime.UtcNow);

            repository.Update(existing);

            await context.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new RefreshTokenRepository(
                verificationContext);

        var result =
            await verificationRepository
                .GetByHashAsync(token.TokenHash);

        Assert.NotNull(result);

        Assert.True(result.IsRevoked);

        Assert.NotNull(result.RevokedAtUtc);
    }

    [Fact]
    public async Task Rotate_ShouldPersistReplacementAndRevocation()
    {
        var user = await CreateUserAsync();

        var original = CreateToken(user.Id);

        await SeedTokenAsync(original);

        var replacement = CreateToken(
            user.Id,
            original.FamilyId);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var repository =
                new RefreshTokenRepository(context);

            var existing =
                await repository.GetByHashAsync(
                    original.TokenHash);

            Assert.NotNull(existing);

            await repository.AddAsync(
                replacement);

            existing.Rotate(
                replacement,
                DateTime.UtcNow);

            repository.Update(existing);

            await context.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new RefreshTokenRepository(
                verificationContext);

        var oldToken =
            await verificationRepository
                .GetByHashAsync(original.TokenHash);

        var newToken =
            await verificationRepository
                .GetByHashAsync(replacement.TokenHash);

        Assert.NotNull(oldToken);

        Assert.NotNull(newToken);

        Assert.True(oldToken.IsRevoked);

        Assert.Equal(
            newToken.Id,
            oldToken.ReplacedByTokenId);

        Assert.True(
            newToken.IsActive(DateTime.UtcNow));

        Assert.Equal(
            oldToken.FamilyId,
            newToken.FamilyId);
    }

    [Fact]
    public async Task Update_ShouldRejectDetachedToken()
    {
        var user = await CreateUserAsync();

        var token = CreateToken(user.Id);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        Assert.Throws<InvalidOperationException>(
            () => repository.Update(token));
    }

    [Fact]
    public async Task Revoke_ShouldDetectConcurrentUpdate()
    {
        var user = await CreateUserAsync();

        var token = CreateToken(user.Id);

        await SeedTokenAsync(token);

        await using var firstContext =
            _fixture.CreateDbContext();

        await using var secondContext =
            _fixture.CreateDbContext();

        var firstRepository =
            new RefreshTokenRepository(firstContext);

        var secondRepository =
            new RefreshTokenRepository(secondContext);

        var firstToken =
            await firstRepository.GetByHashAsync(
                token.TokenHash);

        var secondToken =
            await secondRepository.GetByHashAsync(
                token.TokenHash);

        Assert.NotNull(firstToken);

        Assert.NotNull(secondToken);

        firstToken.Revoke(DateTime.UtcNow);

        secondToken.Revoke(DateTime.UtcNow);

        firstRepository.Update(firstToken);

        secondRepository.Update(secondToken);

        await firstContext.SaveChangesAsync();

        await Assert.ThrowsAsync<
            DbUpdateConcurrencyException>(
                () => secondContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Rotate_ShouldRejectConcurrentRotationAndRollbackReplacement()
    {
        var user = await CreateUserAsync();

        var original = CreateToken(user.Id);

        await SeedTokenAsync(original);

        await using var firstContext =
            _fixture.CreateDbContext();

        await using var secondContext =
            _fixture.CreateDbContext();

        var firstRepository =
            new RefreshTokenRepository(firstContext);

        var secondRepository =
            new RefreshTokenRepository(secondContext);

        var firstToken =
            await firstRepository.GetByHashAsync(
                original.TokenHash);

        var secondToken =
            await secondRepository.GetByHashAsync(
                original.TokenHash);

        Assert.NotNull(firstToken);

        Assert.NotNull(secondToken);

        var firstReplacement = CreateToken(
            user.Id,
            original.FamilyId);

        var secondReplacement = CreateToken(
            user.Id,
            original.FamilyId);

        await firstRepository.AddAsync(
            firstReplacement);

        await secondRepository.AddAsync(
            secondReplacement);

        firstToken.Rotate(
            firstReplacement,
            DateTime.UtcNow);

        secondToken.Rotate(
            secondReplacement,
            DateTime.UtcNow);

        firstRepository.Update(firstToken);

        secondRepository.Update(secondToken);

        await firstContext.SaveChangesAsync();

        await Assert.ThrowsAsync<
            DbUpdateConcurrencyException>(
                () => secondContext.SaveChangesAsync());

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new RefreshTokenRepository(
                verificationContext);

        var family =
            await verificationRepository
                .GetByFamilyIdAsync(original.FamilyId);

        Assert.Equal(2, family.Count);

        Assert.Contains(family, token =>
            token.Id == firstReplacement.Id);

        Assert.DoesNotContain(family, token =>
            token.Id == secondReplacement.Id);

        Assert.Single(family, token =>
            token.IsActive(DateTime.UtcNow));

        var persistedOriginal =
            await verificationRepository
                .GetByHashAsync(original.TokenHash);

        Assert.NotNull(persistedOriginal);

        Assert.Equal(
            firstReplacement.Id,
            persistedOriginal.ReplacedByTokenId);
    }

    private async Task<User> CreateUserAsync()
    {
        var user = new User(
            $"User-{Guid.NewGuid():N}",
            $"{Guid.NewGuid():N}@nexusops.com",
            "test-password-hash",
            UserRole.Viewer);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        await repository.AddAsync(user);

        await context.SaveChangesAsync();

        return user;
    }

    private RefreshToken CreateToken(
        Guid userId,
        Guid? familyId = null)
    {
        var generated =
            _generator.GenerateToken();

        return new RefreshToken(
            userId,
            familyId ?? Guid.NewGuid(),
            generated.TokenHash,
            DateTime.UtcNow.AddDays(7));
    }

    private async Task SeedTokenAsync(
        RefreshToken token)
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new RefreshTokenRepository(context);

        await repository.AddAsync(token);

        await context.SaveChangesAsync();
    }
}
