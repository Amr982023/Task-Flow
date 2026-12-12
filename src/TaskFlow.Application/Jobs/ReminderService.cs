using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Settings;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Jobs;

/// <summary>
/// Creates the "approaching due date" and "task became overdue" notifications.
/// Each task is notified once per due date (the task remembers when it was notified).
/// Overdue is never stored as a status: the task keeps its workflow status.
/// </summary>
public sealed class ReminderService : IReminderService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationPublisher _publisher;
    private readonly TimeProvider _time;
    private readonly BackgroundJobSettings _settings;

    public ReminderService(
        IUnitOfWork uow,
        INotificationPublisher publisher,
        TimeProvider time,
        IOptions<BackgroundJobSettings> settings)
    {
        _uow = uow;
        _publisher = publisher;
        _time = time;
        _settings = settings.Value;
    }

    public async Task<int> SendRemindersAsync(CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var handled = 0;

        var dueSoon = await _uow.Tasks.GetDueSoonNeedingNotificationAsync(
            now, TimeSpan.FromHours(_settings.DueSoonWindowHours), _settings.ReminderBatchSize, cancellationToken);

        foreach (var task in dueSoon)
        {
            await _publisher.PublishAsync(
                task.Assignees.Select(a => a.UserId),
                NotificationType.TaskDueSoon,
                "Task due soon",
                $"\"{task.Title}\" is due on {task.DueDate:yyyy-MM-dd HH:mm} UTC.",
                task.ProjectId, task.Id, cancellationToken: cancellationToken);

            task.MarkDueSoonNotified(now);
            handled++;
        }

        var overdue = await _uow.Tasks.GetOverdueNeedingNotificationAsync(now, _settings.ReminderBatchSize, cancellationToken);

        foreach (var task in overdue)
        {
            await _publisher.PublishAsync(
                task.Assignees.Select(a => a.UserId).Append(task.CreatedBy),
                NotificationType.TaskOverdue,
                "Task overdue",
                $"\"{task.Title}\" passed its due date ({task.DueDate:yyyy-MM-dd HH:mm} UTC).",
                task.ProjectId, task.Id, cancellationToken: cancellationToken);

            task.MarkOverdueNotified(now);
            handled++;
        }

        if (handled > 0) await _uow.SaveChangesAsync(cancellationToken);
        return handled;
    }
}
