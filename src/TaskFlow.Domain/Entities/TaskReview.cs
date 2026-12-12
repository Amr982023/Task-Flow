using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>A Team Leader's decision on a submitted task. Approving completes the task in the same transaction.</summary>
public class TaskReview : BaseEntity
{
    private TaskReview() { }

    public int ProjectId { get; private set; }
    public int TaskId { get; private set; }
    public int ReviewerUserId { get; private set; }
    public ReviewDecision Decision { get; private set; }
    public string? Reason { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    public static Result<TaskReview> Create(
        int projectId,
        int taskId,
        int reviewerUserId,
        ReviewDecision decision,
        string? reason,
        DateTime utcNow)
    {
        if (!Enum.IsDefined(decision)) return ProjectTaskErrors.InvalidReviewDecision;

        if (decision == ReviewDecision.Rejected && string.IsNullOrWhiteSpace(reason))
            return ProjectTaskErrors.ReviewReasonRequired;

        return new TaskReview
        {
            ProjectId = projectId,
            TaskId = taskId,
            ReviewerUserId = reviewerUserId,
            Decision = decision,
            Reason = TextNormalizer.Optional(reason),
            ReviewedAt = utcNow
        };
    }
}
