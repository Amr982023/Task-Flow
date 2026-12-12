using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Errors;

public static class ProjectTaskErrors
{
    public static readonly Error NotFound = Error.NotFound("Task.NotFound", "Task was not found.");
    public static readonly Error TitleRequired = Error.Validation("Task.TitleRequired", "Task title is required.");
    public static readonly Error TitleTooLong = Error.Validation("Task.TitleTooLong", "Task title must not exceed 200 characters.");
    public static readonly Error InvalidPriority = Error.Validation("Task.InvalidPriority", "The task priority is invalid.");
    public static readonly Error ReasonRequired = Error.Validation("Task.ReasonRequired", "A reason is required.");
    public static readonly Error CompletedTaskImmutable = Error.Conflict("Task.CompletedImmutable", "A completed task cannot be modified, reassigned, reopened or deleted.");
    public static readonly Error CancelledTaskImmutable = Error.Conflict("Task.CancelledImmutable", "A cancelled task cannot be modified.");
    public static readonly Error NoAssignees = Error.Validation("Task.NoAssignees", "At least one assignee is required.");
    public static readonly Error AssigneeNotMember = Error.Validation("Task.AssigneeNotMember", "Every assignee must be an active Employee member of the project.");
    public static readonly Error NotAssignee = Error.Forbidden("Task.NotAssignee", "You are not assigned to this task.");
    public static readonly Error DependenciesNotFinished = Error.Conflict("Task.DependenciesNotFinished", "The task cannot start before all its predecessor tasks are completed.");
    public static readonly Error NoTeamLeaderForReview = Error.Conflict("Task.NoTeamLeaderForReview", "The task cannot be reviewed until a Team Leader is assigned to the project.");

    public static Error InvalidTransition(ProjectTaskStatus from, ProjectTaskStatus to)
        => Error.Conflict("Task.InvalidTransition", $"Cannot move a task from {from} to {to}.");

    // Dependencies
    public static readonly Error SelfDependency = Error.Validation("Task.SelfDependency", "A task cannot depend on itself.");
    public static readonly Error DependencyAlreadyExists = Error.Conflict("Task.DependencyAlreadyExists", "This dependency already exists.");
    public static readonly Error DependencyCycle = Error.Conflict("Task.DependencyCycle", "This dependency would create a cycle.");
    public static readonly Error DependencyNotFound = Error.NotFound("Task.DependencyNotFound", "Dependency was not found.");

    // Reviews
    public static readonly Error InvalidReviewDecision = Error.Validation("Task.InvalidReviewDecision", "The review decision is invalid.");
    public static readonly Error ReviewReasonRequired = Error.Validation("Task.ReviewReasonRequired", "A reason is required when rejecting a task.");

    // Employee rejection of an assignment
    public static readonly Error RejectionNotFound = Error.NotFound("Task.RejectionNotFound", "Assignment rejection was not found.");
    public static readonly Error RejectionReasonRequired = Error.Validation("Task.RejectionReasonRequired", "A reason is required to reject an assigned task.");
    public static readonly Error RejectionAlreadyHandled = Error.Conflict("Task.RejectionAlreadyHandled", "This rejection has already been handled.");
    public static readonly Error RejectionAlreadyPending = Error.Conflict("Task.RejectionAlreadyPending", "You already have a pending rejection for this task.");

    // Comments
    public static readonly Error CommentNotFound = Error.NotFound("Task.CommentNotFound", "Comment was not found.");
    public static readonly Error CommentRequired = Error.Validation("Task.CommentRequired", "Comment text is required.");
    public static readonly Error CommentTooLong = Error.Validation("Task.CommentTooLong", "Comment must not exceed 4000 characters.");

    // Attachments
    public static readonly Error AttachmentNotFound = Error.NotFound("Task.AttachmentNotFound", "Attachment was not found.");
    public static readonly Error FileNameRequired = Error.Validation("Task.FileNameRequired", "File name is required.");
    public static readonly Error InvalidFileSize = Error.Validation("Task.InvalidFileSize", "File size cannot be negative.");
}
