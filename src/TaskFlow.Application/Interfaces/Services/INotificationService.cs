using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface INotificationService
{
    Task<Result<PagedResult<NotificationDto>>> ListAsync(NotificationQuery query, CancellationToken cancellationToken = default);
    Task<Result<UnreadCountDto>> GetUnreadCountAsync(CancellationToken cancellationToken = default);
    Task<Result> MarkReadAsync(int notificationId, CancellationToken cancellationToken = default);
    Task<Result> MarkAllReadAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<NotificationPreferenceDto>>> GetPreferencesAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<NotificationPreferenceDto>>> UpdatePreferencesAsync(UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken = default);
}
