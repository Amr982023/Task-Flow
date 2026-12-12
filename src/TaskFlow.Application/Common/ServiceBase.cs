using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Common;

/// <summary>Shared plumbing for services: Unit of Work, current user, clock.</summary>
public abstract class ServiceBase
{
    protected ServiceBase(IUnitOfWork uow, ICurrentUserService currentUser, TimeProvider timeProvider)
    {
        Uow = uow;
        CurrentUser = currentUser;
        Time = timeProvider;
    }

    protected IUnitOfWork Uow { get; }
    protected ICurrentUserService CurrentUser { get; }
    protected TimeProvider Time { get; }

    protected DateTime UtcNow => Time.GetUtcNow().UtcDateTime;

    protected Result<int> GetCurrentUserId()
        => CurrentUser.UserId is { } id ? id : CommonErrors.Unauthenticated;

    protected Result RequireAdmin()
        => CurrentUser.IsAdmin ? Result.Success() : Result.Failure(CommonErrors.AdminOnly);
}
