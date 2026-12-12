using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Notifications;

public sealed record NotificationDto(
    int Id,
    int? ProjectId,
    int? TaskId,
    NotificationType Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAt);

public sealed record UnreadCountDto(int Count);

public class NotificationQuery : PaginationParams
{
    public bool UnreadOnly { get; set; }
}

public sealed record NotificationPreferenceDto(NotificationType Type, bool InAppEnabled, bool EmailEnabled);

public sealed record UpdateNotificationPreferencesRequest(IReadOnlyList<NotificationPreferenceDto> Preferences);
