using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>
/// An Employee rejecting a task assigned to them. A Team Leader handles it afterwards.
/// The actions available to the Team Leader are still an open business decision,
/// so only the rejection and its handled state are modelled here.
/// </summary>
public class TaskAssignmentRejection : BaseEntity, IVersioned
{
    private TaskAssignmentRejection() { }

    public int ProjectId { get; private set; }
    public int TaskId { get; private set; }
    public int UserId { get; private set; }
    public string Reason { get; private set; } = null!;
    public AssignmentRejectionStatus Status { get; private set; }
    public int? HandledBy { get; private set; }
    public DateTime? HandledAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public uint RowVersion { get; private set; }

    public static Result<TaskAssignmentRejection> Create(int projectId, int taskId, int userId, string reason, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ProjectTaskErrors.RejectionReasonRequired;

        return new TaskAssignmentRejection
        {
            ProjectId = projectId,
            TaskId = taskId,
            UserId = userId,
            Reason = reason.Trim(),
            Status = AssignmentRejectionStatus.Pending,
            CreatedAt = utcNow
        };
    }

    public Result MarkHandled(int handledBy, DateTime utcNow)
    {
        if (Status == AssignmentRejectionStatus.Handled)
            return Result.Failure(ProjectTaskErrors.RejectionAlreadyHandled);

        Status = AssignmentRejectionStatus.Handled;
        HandledBy = handledBy;
        HandledAt = utcNow;
        return Result.Success();
    }
}
