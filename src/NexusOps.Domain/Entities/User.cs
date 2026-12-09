using System.Net.Mail;
using NexusOps.Domain.Common;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;

namespace NexusOps.Domain.Entities;

public sealed class User : BaseEntity
{
    public string FullName { get; private set; }

    public string Email { get; private set; }

    public string PasswordHash { get; private set; }

    public UserRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public User(
        string fullName,
        string email,
        string passwordHash,
        UserRole role = UserRole.Viewer)
    {
        FullName = ValidateFullName(fullName);

        Email = NormalizeEmail(email);

        ValidatePasswordHash(passwordHash);

        ValidateRole(role);

        PasswordHash = passwordHash;

        Role = role;

        IsActive = true;
    }

    public void UpdateFullName(string fullName)
    {
        FullName = ValidateFullName(fullName);

        MarkAsUpdated();
    }

    public void UpdateEmail(string email)
    {
        Email = NormalizeEmail(email);

        MarkAsUpdated();
    }

    public void ChangePasswordHash(string passwordHash)
    {
        ValidatePasswordHash(passwordHash);

        PasswordHash = passwordHash;

        MarkAsUpdated();
    }

    public void ChangeRole(UserRole role)
    {
        ValidateRole(role);

        if (Role == role)
        {
            return;
        }

        Role = role;

        MarkAsUpdated();
    }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;

        MarkAsUpdated();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;

        MarkAsUpdated();
    }

    public void RecordLogin()
    {
        if (!IsActive)
        {
            throw new DomainException(
                "Inactive users cannot log in.");
        }

        LastLoginAt = DateTime.UtcNow;

        MarkAsUpdated();
    }

    private static string ValidateFullName(
        string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException(
                "User full name cannot be empty.");
        }

        var normalizedName = fullName.Trim();

        if (normalizedName.Length > 150)
        {
            throw new DomainException(
                "User full name cannot exceed 150 characters.");
        }

        return normalizedName;
    }

    private static string NormalizeEmail(
        string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException(
                "User email cannot be empty.");
        }

        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        if (normalizedEmail.Length > 254 ||
            !MailAddress.TryCreate(
                normalizedEmail,
                out var address) ||
            address.Address != normalizedEmail)
        {
            throw new DomainException(
                "Invalid email address.");
        }

        return normalizedEmail;
    }

    private static void ValidatePasswordHash(
        string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException(
                "Password hash cannot be empty.");
        }

        if (passwordHash.Length > 512)
        {
            throw new DomainException(
                "Password hash cannot exceed 512 characters.");
        }
    }

    private static void ValidateRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new DomainException(
                "Invalid user role.");
        }
    }
}
