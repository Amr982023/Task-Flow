using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>An in-app notification. It is written in the same transaction as the business change.</summary>
public class Notification : BaseEntity
{
    public const int TitleMaxLength = 200;

    private Notification() { }

    public int UserId { get; private set; }
    public int? ProjectId { get; private set; }
    public int? TaskId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public DateTime? ReadAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public bool IsRead => ReadAt.HasValue;

    public static Result<Notification> Create(
        int userId,
        NotificationType type,
        string title,
        string message,
        int? projectId,
        int? taskId,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            return Error.Validation("Notification.ContentRequired", "Notification title and message are required.");

        if (title.Trim().Length > TitleMaxLength)
            return Error.Validation("Notification.TitleTooLong", "Notification title must not exceed 200 characters.");

        return new Notification
        {
            UserId = userId,
            ProjectId = projectId,
            TaskId = taskId,
            Type = type,
            Title = title.Trim(),
            Message = message.Trim(),
            CreatedAt = utcNow
        };
    }

    public void MarkAsRead(DateTime utcNow)
    {
        ReadAt ??= utcNow;
    }
}
