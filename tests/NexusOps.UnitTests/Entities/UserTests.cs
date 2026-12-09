using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using Xunit;

namespace NexusOps.UnitTests.Entities;

public sealed class UserTests
{
    private const string ValidName = "NexusOps User";

    private const string ValidEmail =
        "user@nexusops.com";

    private const string ValidPasswordHash =
        "test-password-hash";

    [Fact]
    public void Constructor_ShouldCreateUser()
    {
        var user = CreateUser();

        Assert.NotEqual(Guid.Empty, user.Id);

        Assert.Equal(ValidName, user.FullName);

        Assert.Equal(ValidEmail, user.Email);

        Assert.Equal(
            ValidPasswordHash,
            user.PasswordHash);

        Assert.Equal(
            UserRole.Viewer,
            user.Role);

        Assert.True(user.IsActive);

        Assert.Null(user.LastLoginAt);

        Assert.Null(user.UpdatedAt);

        Assert.Equal(
            DateTimeKind.Utc,
            user.CreatedAt.Kind);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Operator)]
    [InlineData(UserRole.Viewer)]
    public void Constructor_ShouldAcceptValidRoles(
        UserRole role)
    {
        var user = CreateUser(role);

        Assert.Equal(role, user.Role);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Constructor_ShouldRejectEmptyName(
        string? fullName)
    {
        Assert.Throws<DomainException>(() =>
            new User(
                fullName!,
                ValidEmail,
                ValidPasswordHash));
    }

    [Fact]
    public void Constructor_ShouldRejectLongName()
    {
        Assert.Throws<DomainException>(() =>
            new User(
                new string('a', 151),
                ValidEmail,
                ValidPasswordHash));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("invalid-email")]
    [InlineData("user@")]
    public void Constructor_ShouldRejectInvalidEmail(
        string? email)
    {
        Assert.Throws<DomainException>(() =>
            new User(
                ValidName,
                email!,
                ValidPasswordHash));
    }

    [Fact]
    public void Constructor_ShouldNormalizeEmail()
    {
        var user = new User(
            ValidName,
            "  USER@NEXUSOPS.COM  ",
            ValidPasswordHash);

        Assert.Equal(
            "user@nexusops.com",
            user.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Constructor_ShouldRejectEmptyPasswordHash(
        string? passwordHash)
    {
        Assert.Throws<DomainException>(() =>
            new User(
                ValidName,
                ValidEmail,
                passwordHash!));
    }

    [Fact]
    public void Constructor_ShouldRejectLongPasswordHash()
    {
        Assert.Throws<DomainException>(() =>
            new User(
                ValidName,
                ValidEmail,
                new string('a', 513)));
    }

    [Fact]
    public void Constructor_ShouldRejectInvalidRole()
    {
        Assert.Throws<DomainException>(() =>
            CreateUser((UserRole)999));
    }

    [Fact]
    public void UpdateFullName_ShouldUpdateName()
    {
        var user = CreateUser();

        user.UpdateFullName("  Updated User  ");

        Assert.Equal(
            "Updated User",
            user.FullName);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void UpdateEmail_ShouldNormalizeNewEmail()
    {
        var user = CreateUser();

        user.UpdateEmail(
            "  NEW@NEXUSOPS.COM  ");

        Assert.Equal(
            "new@nexusops.com",
            user.Email);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void ChangePasswordHash_ShouldUpdateHash()
    {
        var user = CreateUser();

        user.ChangePasswordHash("new-password-hash");

        Assert.Equal(
            "new-password-hash",
            user.PasswordHash);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void ChangeRole_ShouldUpdateRole()
    {
        var user = CreateUser();

        user.ChangeRole(UserRole.Operator);

        Assert.Equal(
            UserRole.Operator,
            user.Role);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void ChangeRole_ShouldRejectInvalidRole()
    {
        var user = CreateUser();

        Assert.Throws<DomainException>(() =>
            user.ChangeRole((UserRole)999));

        Assert.Equal(
            UserRole.Viewer,
            user.Role);
    }

    [Fact]
    public void ChangeRole_ShouldIgnoreSameRole()
    {
        var user = CreateUser();

        user.ChangeRole(UserRole.Viewer);

        Assert.Null(user.UpdatedAt);
    }

    [Fact]
    public void Deactivate_ShouldDisableUser()
    {
        var user = CreateUser();

        user.Deactivate();

        Assert.False(user.IsActive);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void Activate_ShouldEnableUser()
    {
        var user = CreateUser();

        user.Deactivate();

        user.Activate();

        Assert.True(user.IsActive);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void RecordLogin_ShouldUpdateLastLoginAt()
    {
        var user = CreateUser();

        var before = DateTime.UtcNow;

        user.RecordLogin();

        var after = DateTime.UtcNow;

        Assert.NotNull(user.LastLoginAt);

        Assert.InRange(
            user.LastLoginAt.Value,
            before,
            after);

        Assert.Equal(
            DateTimeKind.Utc,
            user.LastLoginAt.Value.Kind);

        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void RecordLogin_ShouldRejectInactiveUser()
    {
        var user = CreateUser();

        user.Deactivate();

        Assert.Throws<DomainException>(() =>
            user.RecordLogin());

        Assert.Null(user.LastLoginAt);
    }

    private static User CreateUser(
        UserRole role = UserRole.Viewer)
    {
        return new User(
            ValidName,
            ValidEmail,
            ValidPasswordHash,
            role);
    }
}
