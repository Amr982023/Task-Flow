using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class NotificationService : ServiceBase, INotificationService
{
    private static readonly Error NotFound = Error.NotFound("Notification.NotFound", "Notification was not found.");
    private static readonly Error InvalidType = Error.Validation("Notification.InvalidType", "The notification type is invalid.");

    public NotificationService(IUnitOfWork uow, ICurrentUserService currentUser, TimeProvider timeProvider)
        : base(uow, currentUser, timeProvider)
    {
    }

    public async Task<Result<PagedResult<NotificationDto>>> ListAsync(NotificationQuery query, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        var page = await Uow.Notifications.GetPagedForUserAsync(
            userId.Value, query.UnreadOnly, query.PageNumber, query.PageSize, cancellationToken);

        return new PagedResult<NotificationDto>(
            page.Items.Select(n => n.ToDto()).ToList(), query.PageNumber, query.PageSize, page.TotalCount);
    }

    public async Task<Result<UnreadCountDto>> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        return new UnreadCountDto(await Uow.Notifications.CountUnreadAsync(userId.Value, cancellationToken));
    }

    public async Task<Result> MarkReadAsync(int notificationId, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return Result.Failure(userId.Error);

        var notification = await Uow.Notifications.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.UserId != userId.Value) return Result.Failure(NotFound);

        notification.MarkAsRead(UtcNow);
        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return Result.Failure(userId.Error);

        var unread = await Uow.Notifications.GetUnreadForUserAsync(userId.Value, cancellationToken);
        var now = UtcNow;
        foreach (var notification in unread) notification.MarkAsRead(now);

        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<NotificationPreferenceDto>>> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        return Result.Success(await LoadPreferencesAsync(userId.Value, cancellationToken));
    }

    public async Task<Result<IReadOnlyList<NotificationPreferenceDto>>> UpdatePreferencesAsync(
        UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        if (request.Preferences.Any(p => !Enum.IsDefined(p.Type))) return InvalidType;

        var existing = (await Uow.NotificationPreferences.GetByUserAsync(userId.Value, cancellationToken))
            .ToDictionary(p => p.NotificationType);

        foreach (var preference in request.Preferences)
        {
            if (existing.TryGetValue(preference.Type, out var current))
                current.Update(preference.InAppEnabled, preference.EmailEnabled);
            else
                await Uow.NotificationPreferences.AddAsync(
                    NotificationPreference.Create(userId.Value, preference.Type, preference.InAppEnabled, preference.EmailEnabled),
                    cancellationToken);
        }

        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success(await LoadPreferencesAsync(userId.Value, cancellationToken));
    }

    private async Task<IReadOnlyList<NotificationPreferenceDto>> LoadPreferencesAsync(int userId, CancellationToken cancellationToken)
    {
        var stored = (await Uow.NotificationPreferences.GetByUserAsync(userId, cancellationToken))
            .ToDictionary(p => p.NotificationType);

        // A type without a stored row is enabled on both channels.
        return Enum.GetValues<NotificationType>()
            .Select(type => stored.TryGetValue(type, out var p)
                ? new NotificationPreferenceDto(type, p.InAppEnabled, p.EmailEnabled)
                : new NotificationPreferenceDto(type, true, true))
            .ToList();
    }
}
