using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Common;

public static class CommonErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("Auth.Unauthenticated", "You must be signed in.");
    public static readonly Error AdminOnly = Error.Forbidden("Auth.AdminOnly", "Only an administrator can perform this action.");
    public static readonly Error Forbidden = Error.Forbidden("Auth.Forbidden", "You are not allowed to perform this action.");
    public static readonly Error ValidationFailed = Error.Validation("Validation.Failed", "The request is invalid.");
}
