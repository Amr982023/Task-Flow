using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class AuthService : ServiceBase, IAuthService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
        : base(uow, currentUser, timeProvider)
    {
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await Uow.Users.GetByEmailAsync(email, cancellationToken);

        // Same error for "unknown email" and "wrong password" so the API does not reveal which emails exist.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            return UserErrors.InvalidCredentials;

        if (!user.IsActive) return UserErrors.Inactive;

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token.Token, token.ExpiresAtUtc, user.ToDto());
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        var user = await Uow.Users.GetByIdAsync(userId.Value, cancellationToken);
        if (user is null) return UserErrors.NotFound;
        if (!user.IsActive) return UserErrors.Inactive;

        return user.ToDto();
    }

    public async Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return Result.Failure(userId.Error);

        var user = await Uow.Users.GetByIdAsync(userId.Value, cancellationToken);
        if (user is null) return Result.Failure(UserErrors.NotFound);

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return Result.Failure(UserErrors.InvalidCredentials);

        var changed = user.ChangePasswordHash(_passwordHasher.Hash(request.NewPassword));
        if (changed.IsFailure) return changed;

        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
