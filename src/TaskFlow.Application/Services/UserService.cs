using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class UserService : ServiceBase, IUserService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IActivityLogger _activityLogger;

    public UserService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IPasswordHasher passwordHasher,
        IActivityLogger activityLogger)
        : base(uow, currentUser, timeProvider)
    {
        _passwordHasher = passwordHasher;
        _activityLogger = activityLogger;
    }

    public async Task<Result<PagedResult<UserDto>>> SearchAsync(UserQuery query, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var page = await Uow.Users.SearchAsync(
            new UserFilter(query.Search, query.IsActive, query.SystemRole),
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        return new PagedResult<UserDto>(
            page.Items.Select(u => u.ToDto()).ToList(), query.PageNumber, query.PageSize, page.TotalCount);
    }

    public async Task<Result<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var user = await Uow.Users.GetByIdAsync(id, cancellationToken);
        return user is null ? UserErrors.NotFound : user.ToDto();
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        if (await Uow.Users.EmailExistsAsync(request.Email.Trim().ToLowerInvariant(), null, cancellationToken))
            return UserErrors.EmailAlreadyExists;

        var created = Domain.Entities.User.Create(
            request.FullName,
            request.Email,
            _passwordHasher.Hash(request.Password),
            request.SystemRole,
            request.Phone,
            UtcNow);

        if (created.IsFailure) return created.Error;
        var user = created.Value;

        return await Uow.ExecuteInTransactionAsync<Result<UserDto>>(async () =>
        {
            await Uow.Users.AddAsync(user, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken); // the new Id is needed for the log

            await _activityLogger.LogAsync(ActivityAction.UserCreated, null, null,
                new { userId = user.Id, user.Email, user.SystemRole }, cancellationToken: cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);

            return user.ToDto();
        }, cancellationToken);
    }

    public async Task<Result<UserDto>> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var user = await Uow.Users.GetByIdAsync(id, cancellationToken);
        if (user is null) return UserErrors.NotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(user, rowVersion);

        var updated = user.UpdateProfile(request.FullName, request.Phone);
        if (updated.IsFailure) return updated.Error;

        await _activityLogger.LogAsync(ActivityAction.UserUpdated, null, null, new { userId = user.Id }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        return user.ToDto();
    }

    public async Task<Result<UserDto>> ChangeSystemRoleAsync(int id, ChangeSystemRoleRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        // An admin cannot change his own role (it could leave the system without any admin).
        if (CurrentUser.UserId == id) return CommonErrors.Forbidden;

        var user = await Uow.Users.GetByIdAsync(id, cancellationToken);
        if (user is null) return UserErrors.NotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(user, rowVersion);

        user.ChangeSystemRole(request.SystemRole);

        await _activityLogger.LogAsync(ActivityAction.UserUpdated, null, null,
            new { userId = user.Id, systemRole = request.SystemRole }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        return user.ToDto();
    }

    public async Task<Result<UserDto>> SetActiveAsync(int id, SetUserActiveRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        if (CurrentUser.UserId == id && !request.IsActive) return CommonErrors.Forbidden;

        var user = await Uow.Users.GetByIdAsync(id, cancellationToken);
        if (user is null) return UserErrors.NotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(user, rowVersion);

        var changed = request.IsActive ? user.Activate() : user.Deactivate();
        if (changed.IsFailure) return changed.Error;

        await _activityLogger.LogAsync(
            request.IsActive ? ActivityAction.UserActivated : ActivityAction.UserDeactivated,
            null, null, new { userId = user.Id }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        return user.ToDto();
    }

    public async Task<Result<IReadOnlyList<UserSummaryDto>>> LookupAsync(string? search, CancellationToken cancellationToken = default)
    {
        if (!CurrentUser.IsAuthenticated) return CommonErrors.Unauthenticated;

        var page = await Uow.Users.SearchAsync(new UserFilter(search, true), 1, 20, cancellationToken);
        return page.Items.Select(u => u.ToSummaryDto()).ToList();
    }
}
