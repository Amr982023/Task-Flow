using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>
/// A task inside a project. Holds the task state machine:
/// Created -> Assigned -> InProgress -> UnderReview -> (Reject -> InProgress | Approve -> Completed),
/// plus Cancelled. Completed and Cancelled are terminal.
/// Who may call each method is decided in the service layer; this class only enforces the rules of the model.
/// </summary>
public class ProjectTask : BaseEntity, IVersioned
{
    public const int TitleMaxLength = 200;

    private readonly List<TaskAssignee> _assignees = new();

    private ProjectTask() { }

    public int ProjectId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public TaskPriority Priority { get; private set; }
    public ProjectTaskStatus Status { get; private set; }
    public int CreatedBy { get; private set; }
    public DateTime? DueDate { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    // Reminder bookkeeping, so the background job never notifies twice for the same due date.
    public DateTime? DueSoonNotifiedAt { get; private set; }
    public DateTime? OverdueNotifiedAt { get; private set; }

    // Soft delete.
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public int? DeletedBy { get; private set; }
    public string? DeletionReason { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public uint RowVersion { get; private set; }

    public Project Project { get; private set; } = null!;
    public IReadOnlyCollection<TaskAssignee> Assignees => _assignees;

    public bool IsTerminal => Status is ProjectTaskStatus.Completed or ProjectTaskStatus.Cancelled;

    /// <summary>Overdue is an indicator, never a status: the workflow status is left untouched.</summary>
    public bool IsOverdue(DateTime utcNow)
        => DueDate.HasValue && DueDate.Value < utcNow && !IsTerminal && !IsDeleted;

    public static Result<ProjectTask> Create(
        int projectId,
        string title,
        string? description,
        TaskPriority priority,
        DateTime? dueDate,
        int createdBy,
        DateTime utcNow)
    {
        var titleCheck = ValidateTitle(title);
        if (titleCheck.IsFailure) return titleCheck.Error;

        if (!Enum.IsDefined(priority)) return ProjectTaskErrors.InvalidPriority;

        return new ProjectTask
        {
            ProjectId = projectId,
            Title = title.Trim(),
            Description = TextNormalizer.Optional(description),
            Priority = priority,
            Status = ProjectTaskStatus.Created,
            CreatedBy = createdBy,
            DueDate = dueDate.ToUtc(),
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };
    }

    /// <summary>Success when the task can still be changed (not deleted, completed or cancelled).</summary>
    public Result EnsureModifiable()
    {
        if (IsDeleted) return Result.Failure(ProjectTaskErrors.NotFound);

        return Status switch
        {
            ProjectTaskStatus.Completed => Result.Failure(ProjectTaskErrors.CompletedTaskImmutable),
            ProjectTaskStatus.Cancelled => Result.Failure(ProjectTaskErrors.CancelledTaskImmutable),
            _ => Result.Success()
        };
    }

    public Result UpdateDetails(string title, string? description, TaskPriority priority, DateTime? dueDate, DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        var titleCheck = ValidateTitle(title);
        if (titleCheck.IsFailure) return titleCheck;

        if (!Enum.IsDefined(priority)) return Result.Failure(ProjectTaskErrors.InvalidPriority);

        var newDueDate = dueDate.ToUtc();
        if (newDueDate != DueDate)
        {
            // A new due date means reminders must be sent again.
            DueSoonNotifiedAt = null;
            OverdueNotifiedAt = null;
        }

        Title = title.Trim();
        Description = TextNormalizer.Optional(description);
        Priority = priority;
        DueDate = newDueDate;
        Touch(utcNow);
        return Result.Success();
    }

    /// <summary>Called after assignees are added. Created -> Assigned; any other status is left unchanged.</summary>
    public Result OnAssigned(DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (Status == ProjectTaskStatus.Created)
        {
            Status = ProjectTaskStatus.Assigned;
            Touch(utcNow);
        }

        return Result.Success();
    }

    /// <summary>Assigned -> InProgress. Calling it again when already InProgress is a no-op (another assignee started).</summary>
    public Result Start(DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (Status == ProjectTaskStatus.InProgress) return Result.Success();

        if (Status != ProjectTaskStatus.Assigned)
            return Result.Failure(ProjectTaskErrors.InvalidTransition(Status, ProjectTaskStatus.InProgress));

        Status = ProjectTaskStatus.InProgress;
        Touch(utcNow);
        return Result.Success();
    }

    /// <summary>InProgress -> UnderReview. Overdue tasks can still be submitted.</summary>
    public Result SubmitForReview(DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (Status != ProjectTaskStatus.InProgress)
            return Result.Failure(ProjectTaskErrors.InvalidTransition(Status, ProjectTaskStatus.UnderReview));

        Status = ProjectTaskStatus.UnderReview;
        Touch(utcNow);
        return Result.Success();
    }

    /// <summary>UnderReview -> Completed. The Approved decision itself is stored in task_reviews.</summary>
    public Result Approve(DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (Status != ProjectTaskStatus.UnderReview)
            return Result.Failure(ProjectTaskErrors.InvalidTransition(Status, ProjectTaskStatus.Completed));

        Status = ProjectTaskStatus.Completed;
        CompletedAt = utcNow;
        Touch(utcNow);
        return Result.Success();
    }

    /// <summary>UnderReview -> InProgress. The rejection reason is stored in task_reviews.</summary>
    public Result Reject(DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (Status != ProjectTaskStatus.UnderReview)
            return Result.Failure(ProjectTaskErrors.InvalidTransition(Status, ProjectTaskStatus.InProgress));

        Status = ProjectTaskStatus.InProgress;
        Touch(utcNow);
        return Result.Success();
    }

    public Result Cancel(string reason, DateTime utcNow)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        if (string.IsNullOrWhiteSpace(reason)) return Result.Failure(ProjectTaskErrors.ReasonRequired);

        Status = ProjectTaskStatus.Cancelled;
        Touch(utcNow);
        return Result.Success();
    }

    public Result SoftDelete(int deletedBy, string reason, DateTime utcNow)
    {
        if (IsDeleted) return Result.Failure(ProjectTaskErrors.NotFound);
        if (Status == ProjectTaskStatus.Completed) return Result.Failure(ProjectTaskErrors.CompletedTaskImmutable);
        if (string.IsNullOrWhiteSpace(reason)) return Result.Failure(ProjectTaskErrors.ReasonRequired);

        IsDeleted = true;
        DeletedAt = utcNow;
        DeletedBy = deletedBy;
        DeletionReason = reason.Trim();
        Touch(utcNow);
        return Result.Success();
    }

    /// <summary>
    /// Touches the row. Used when something attached to the task changes (e.g. its assignees),
    /// so the task's concurrency token changes too and concurrent edits are detected.
    /// </summary>
    public void MarkUpdated(DateTime utcNow) => Touch(utcNow);

    public void MarkDueSoonNotified(DateTime utcNow) => DueSoonNotifiedAt = utcNow;

    public void MarkOverdueNotified(DateTime utcNow) => OverdueNotifiedAt = utcNow;

    private void Touch(DateTime utcNow) => UpdatedAt = utcNow;

    private static Result ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return Result.Failure(ProjectTaskErrors.TitleRequired);
        if (title.Trim().Length > TitleMaxLength) return Result.Failure(ProjectTaskErrors.TitleTooLong);
        return Result.Success();
    }
}
