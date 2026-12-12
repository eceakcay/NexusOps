using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Infrastructure.Persistence;
using NexusOps.Infrastructure.Persistence.Repositories;
using NexusOps.IntegrationTests.Fixtures;
using Xunit;

namespace NexusOps.IntegrationTests.Repositories;

public sealed class UserRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public UserRepositoryTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistUser()
    {
        var user = CreateUser(UserRole.Operator);

        await SeedUserAsync(user);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var result =
            await repository.GetByIdAsync(user.Id);

        Assert.NotNull(result);

        Assert.Equal(user.Id, result.Id);

        Assert.Equal(
            user.FullName,
            result.FullName);

        Assert.Equal(
            user.Email,
            result.Email);

        Assert.Equal(
            user.PasswordHash,
            result.PasswordHash);

        Assert.Equal(
            UserRole.Operator,
            result.Role);

        Assert.True(result.IsActive);

        Assert.Null(result.LastLoginAt);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserDoesNotExist_ShouldReturnNull()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var result =
            await repository.GetByIdAsync(
                Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldReturnUser()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var result =
            await repository.GetByEmailAsync(
                user.Email);

        Assert.NotNull(result);

        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldNormalizeEmail()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var result =
            await repository.GetByEmailAsync(
                $"  {user.Email.ToUpperInvariant()}  ");

        Assert.NotNull(result);

        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task GetByEmailAsync_WhenEmailDoesNotExist_ShouldReturnNull()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var result =
            await repository.GetByEmailAsync(
                $"{Guid.NewGuid():N}@nexusops.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task ExistsByEmailAsync_WhenUserExists_ShouldReturnTrue()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var exists =
            await repository.ExistsByEmailAsync(
                $"  {user.Email.ToUpperInvariant()}  ");

        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsByEmailAsync_WhenUserDoesNotExist_ShouldReturnFalse()
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var exists =
            await repository.ExistsByEmailAsync(
                $"{Guid.NewGuid():N}@nexusops.com");

        Assert.False(exists);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPersistedUsers()
    {
        var firstUser = CreateUser();

        var secondUser = CreateUser();

        await SeedUserAsync(firstUser);

        await SeedUserAsync(secondUser);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var users =
            await repository.GetAllAsync();

        Assert.Contains(
            users,
            user => user.Id == firstUser.Id);

        Assert.Contains(
            users,
            user => user.Id == secondUser.Id);
    }

    [Fact]
    public async Task Update_ShouldPersistUserChanges()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        var newEmail =
            $"{Guid.NewGuid():N}@nexusops.com";

        await using (var context =
            _fixture.CreateDbContext())
        {
            var repository =
                new UserRepository(context);

            var unitOfWork =
                new UnitOfWork(context);

            var existingUser =
                await repository.GetByIdAsync(user.Id);

            Assert.NotNull(existingUser);

            existingUser.UpdateFullName(
                "Updated User");

            existingUser.UpdateEmail(newEmail);

            existingUser.ChangeRole(
                UserRole.Operator);

            repository.Update(existingUser);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new UserRepository(verificationContext);

        var result =
            await verificationRepository
                .GetByIdAsync(user.Id);

        Assert.NotNull(result);

        Assert.Equal(
            "Updated User",
            result.FullName);

        Assert.Equal(
            newEmail,
            result.Email);

        Assert.Equal(
            UserRole.Operator,
            result.Role);

        Assert.NotNull(result.UpdatedAt);
    }

    [Fact]
    public async Task Deactivate_ShouldPersistInactiveStatus()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var repository =
                new UserRepository(context);

            var unitOfWork =
                new UnitOfWork(context);

            var existingUser =
                await repository.GetByIdAsync(user.Id);

            Assert.NotNull(existingUser);

            existingUser.Deactivate();

            repository.Update(existingUser);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new UserRepository(verificationContext);

        var result =
            await verificationRepository
                .GetByIdAsync(user.Id);

        Assert.NotNull(result);

        Assert.False(result.IsActive);

        Assert.NotNull(result.UpdatedAt);
    }

    [Fact]
    public async Task RecordLogin_ShouldPersistLastLoginAt()
    {
        var user = CreateUser();

        await SeedUserAsync(user);

        await using (var context =
            _fixture.CreateDbContext())
        {
            var repository =
                new UserRepository(context);

            var unitOfWork =
                new UnitOfWork(context);

            var existingUser =
                await repository.GetByIdAsync(user.Id);

            Assert.NotNull(existingUser);

            existingUser.RecordLogin();

            repository.Update(existingUser);

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationContext =
            _fixture.CreateDbContext();

        var verificationRepository =
            new UserRepository(verificationContext);

        var result =
            await verificationRepository
                .GetByIdAsync(user.Id);

        Assert.NotNull(result);

        Assert.NotNull(result.LastLoginAt);

        Assert.Equal(
            DateTimeKind.Utc,
            result.LastLoginAt.Value.Kind);
    }

    [Fact]
    public async Task AddAsync_ShouldRejectDuplicateEmail()
    {
        var firstUser = CreateUser();

        await SeedUserAsync(firstUser);

        var secondUser = new User(
            "Duplicate User",
            firstUser.Email.ToUpperInvariant(),
            "test-password-hash",
            UserRole.Viewer);

        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var unitOfWork =
            new UnitOfWork(context);

        await repository.AddAsync(secondUser);

        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                async () =>
                {
                    await unitOfWork.SaveChangesAsync();
                });

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgresException.SqlState);

        Assert.Equal(
            "IX_Users_Email",
            postgresException.ConstraintName);
    }

    private async Task SeedUserAsync(User user)
    {
        await using var context =
            _fixture.CreateDbContext();

        var repository =
            new UserRepository(context);

        var unitOfWork =
            new UnitOfWork(context);

        await repository.AddAsync(user);

        await unitOfWork.SaveChangesAsync();
    }

    private static User CreateUser(
        UserRole role = UserRole.Viewer)
    {
        return new User(
            $"User-{Guid.NewGuid():N}",
            $"{Guid.NewGuid():N}@nexusops.com",
            "test-password-hash",
            role);
    }
}
