using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

public class User : BaseEntity, IVersioned
{
    public const int FullNameMaxLength = 150;
    public const int EmailMaxLength = 255;
    public const int PhoneMaxLength = 30;

    private User() { }

    public string FullName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string PasswordHash { get; private set; } = null!;
    public SystemRole SystemRole { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public uint RowVersion { get; private set; }

    public bool IsAdmin => SystemRole == SystemRole.Admin;

    public static Result<User> Create(
        string fullName,
        string email,
        string passwordHash,
        SystemRole systemRole,
        string? phone,
        DateTime utcNow)
    {
        var name = ValidateFullName(fullName);
        if (name.IsFailure) return name.Error;

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.IsFailure) return normalizedEmail.Error;

        if (string.IsNullOrWhiteSpace(passwordHash)) return UserErrors.PasswordHashRequired;

        var phoneCheck = ValidatePhone(phone);
        if (phoneCheck.IsFailure) return phoneCheck.Error;

        return new User
        {
            FullName = fullName.Trim(),
            Email = normalizedEmail.Value,
            Phone = TextNormalizer.Optional(phone),
            PasswordHash = passwordHash,
            SystemRole = systemRole,
            IsActive = true,
            CreatedAt = utcNow
        };
    }

    public Result UpdateProfile(string fullName, string? phone)
    {
        var name = ValidateFullName(fullName);
        if (name.IsFailure) return name;

        var phoneCheck = ValidatePhone(phone);
        if (phoneCheck.IsFailure) return phoneCheck;

        FullName = fullName.Trim();
        Phone = TextNormalizer.Optional(phone);
        return Result.Success();
    }

    public Result ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) return Result.Failure(UserErrors.PasswordHashRequired);
        PasswordHash = passwordHash;
        return Result.Success();
    }

    public void ChangeSystemRole(SystemRole role) => SystemRole = role;

    public Result Activate()
    {
        if (IsActive) return Result.Failure(UserErrors.AlreadyActive);
        IsActive = true;
        return Result.Success();
    }

    public Result Deactivate()
    {
        if (!IsActive) return Result.Failure(UserErrors.AlreadyInactive);
        IsActive = false;
        return Result.Success();
    }

    private static Result ValidateFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return Result.Failure(UserErrors.NameRequired);
        if (fullName.Trim().Length > FullNameMaxLength) return Result.Failure(UserErrors.NameTooLong);
        return Result.Success();
    }

    private static Result ValidatePhone(string? phone)
    {
        if (phone is not null && phone.Trim().Length > PhoneMaxLength) return Result.Failure(UserErrors.PhoneTooLong);
        return Result.Success();
    }

    private static Result<string> NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return UserErrors.EmailRequired;

        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > EmailMaxLength) return UserErrors.EmailTooLong;

        var at = normalized.IndexOf('@');
        var validShape = at > 0
            && at == normalized.LastIndexOf('@')
            && at < normalized.Length - 1
            && normalized.IndexOf('.', at) > at + 1
            && !normalized.EndsWith('.')
            && !normalized.Contains(' ');

        if (!validShape) return UserErrors.EmailInvalid;

        return normalized;
    }
}
