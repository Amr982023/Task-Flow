using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

/// <summary>One row per status change, used as the timeline of a task.</summary>
public class TaskStatusHistory : BaseEntity
{
    private TaskStatusHistory() { }

    public int TaskId { get; private set; }
    public int ChangedBy { get; private set; }
    public ProjectTaskStatus? OldStatus { get; private set; }
    public ProjectTaskStatus NewStatus { get; private set; }
    public string? Reason { get; private set; }
    public DateTime ChangedAt { get; private set; }

    public static TaskStatusHistory Create(
        int taskId,
        int changedBy,
        ProjectTaskStatus? oldStatus,
        ProjectTaskStatus newStatus,
        string? reason,
        DateTime utcNow)
        => new()
        {
            TaskId = taskId,
            ChangedBy = changedBy,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Reason = TextNormalizer.Optional(reason),
            ChangedAt = utcNow
        };
}
