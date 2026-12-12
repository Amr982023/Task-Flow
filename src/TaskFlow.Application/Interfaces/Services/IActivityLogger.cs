using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Interfaces.Services;

/// <summary>
/// Adds an activity log entry to the current Unit of Work.
/// It does not save: the caller saves, so the log is written in the same transaction as the change.
/// </summary>
public interface IActivityLogger
{
    Task LogAsync(
        ActivityAction action,
        int? projectId,
        int? taskId,
        object? details = null,
        string? reason = null,
        int? actorUserId = null,
        CancellationToken cancellationToken = default);
}
