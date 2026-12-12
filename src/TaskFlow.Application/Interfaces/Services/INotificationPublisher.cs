using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Interfaces.Services;

public static class OutboxMessageTypes
{
    public const string EmailNotification = "EmailNotification";
}

public sealed record EmailNotificationPayload(int UserId, string Subject, string Body);

/// <summary>
/// Creates the in-app notification and the outbox message (for the email) for each recipient,
/// following the recipient's preferences. It does not save: the caller saves in the same transaction.
/// </summary>
public interface INotificationPublisher
{
    Task PublishAsync(
        IEnumerable<int> recipientUserIds,
        NotificationType type,
        string title,
        string message,
        int? projectId,
        int? taskId,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default);
}
