using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Errors;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("User.NotFound", "User was not found.");
    public static readonly Error NameRequired = Error.Validation("User.NameRequired", "Full name is required.");
    public static readonly Error NameTooLong = Error.Validation("User.NameTooLong", "Full name must not exceed 150 characters.");
    public static readonly Error EmailRequired = Error.Validation("User.EmailRequired", "Email is required.");
    public static readonly Error EmailInvalid = Error.Validation("User.EmailInvalid", "Email format is invalid.");
    public static readonly Error EmailTooLong = Error.Validation("User.EmailTooLong", "Email must not exceed 255 characters.");
    public static readonly Error EmailAlreadyExists = Error.Conflict("User.EmailAlreadyExists", "A user with this email already exists.");
    public static readonly Error PhoneTooLong = Error.Validation("User.PhoneTooLong", "Phone must not exceed 30 characters.");
    public static readonly Error PasswordHashRequired = Error.Validation("User.PasswordHashRequired", "Password hash is required.");
    public static readonly Error InvalidCredentials = Error.Unauthorized("User.InvalidCredentials", "Invalid email or password.");
    public static readonly Error Inactive = Error.Forbidden("User.Inactive", "This account is deactivated.");
    public static readonly Error AlreadyActive = Error.Conflict("User.AlreadyActive", "The user is already active.");
    public static readonly Error AlreadyInactive = Error.Conflict("User.AlreadyInactive", "The user is already deactivated.");
}
