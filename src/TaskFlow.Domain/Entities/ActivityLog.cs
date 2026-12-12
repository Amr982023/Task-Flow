using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

/// <summary>Audit trail of important business operations. Rows are only ever inserted.</summary>
public class ActivityLog : BaseEntity
{
    private ActivityLog() { }

    public int ActorUserId { get; private set; }
    public int? ProjectId { get; private set; }
    public int? TaskId { get; private set; }
    public ActivityAction Action { get; private set; }

    /// <summary>JSON text (stored as jsonb) with the details of the operation, e.g. previous and new assignees.</summary>
    public string? Details { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static ActivityLog Create(
        int actorUserId,
        ActivityAction action,
        int? projectId,
        int? taskId,
        string? detailsJson,
        string? reason,
        DateTime utcNow)
        => new()
        {
            ActorUserId = actorUserId,
            Action = action,
            ProjectId = projectId,
            TaskId = taskId,
            Details = TextNormalizer.Optional(detailsJson),
            Reason = TextNormalizer.Optional(reason),
            CreatedAt = utcNow
        };
}
