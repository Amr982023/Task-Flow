using System.Text.Json;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class NotificationPublisher : INotificationPublisher
{
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _time;

    public NotificationPublisher(IUnitOfWork uow, TimeProvider time)
    {
        _uow = uow;
        _time = time;
    }

    public async Task PublishAsync(
        IEnumerable<int> recipientUserIds,
        NotificationType type,
        string title,
        string message,
        int? projectId,
        int? taskId,
        int? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        var recipients = recipientUserIds.Distinct().Where(id => id != excludeUserId).ToList();
        if (recipients.Count == 0) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var preferences = (await _uow.NotificationPreferences.GetByUsersAndTypeAsync(recipients, type, cancellationToken))
            .ToDictionary(p => p.UserId);

        foreach (var userId in recipients)
        {
            // No stored preference means both channels are on.
            var inApp = !preferences.TryGetValue(userId, out var pref) || pref.InAppEnabled;
            var email = pref is null || pref.EmailEnabled;

            if (inApp)
            {
                var notification = Notification.Create(userId, type, title, message, projectId, taskId, now);
                if (notification.IsSuccess) await _uow.Notifications.AddAsync(notification.Value, cancellationToken);
            }

            if (email)
            {
                // The email is not sent here: it is written to the outbox in the same transaction
                // and delivered later by the background job.
                var payload = JsonSerializer.Serialize(new EmailNotificationPayload(userId, title, message));
                await _uow.OutboxMessages.AddAsync(
                    OutboxMessage.Create(OutboxMessageTypes.EmailNotification, payload, now), cancellationToken);
            }
        }
    }
}
