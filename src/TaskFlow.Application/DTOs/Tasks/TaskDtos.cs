using System.ComponentModel.DataAnnotations;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Tasks;

public sealed record AssigneeDto(int Id, string FullName);

public sealed record TaskListItemDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Title,
    TaskPriority Priority,
    ProjectTaskStatus Status,
    DateTime? DueDate,
    bool IsOverdue,
    int CreatedBy,
    DateTime CreatedAt,
    IReadOnlyList<AssigneeDto> Assignees);

public sealed record TaskRelatedDto(int TaskId, string Title, ProjectTaskStatus Status);

public sealed record TaskDetailsDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Title,
    string? Description,
    TaskPriority Priority,
    ProjectTaskStatus Status,
    DateTime? DueDate,
    bool IsOverdue,
    DateTime? CompletedAt,
    int CreatedBy,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    uint RowVersion,
    IReadOnlyList<AssigneeDto> Assignees,
    IReadOnlyList<TaskRelatedDto> Predecessors,
    IReadOnlyList<TaskRelatedDto> Dependents);

public sealed record CreateTaskRequest(
    [Required, StringLength(200)] string Title,
    string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    DateTime? DueDate = null,
    IReadOnlyList<int>? AssigneeIds = null);

public sealed record UpdateTaskRequest(
    [Required, StringLength(200)] string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate,
    uint? RowVersion = null);

public sealed record ChangeAssigneesRequest(
    [Required] IReadOnlyList<int> UserIds,
    string? Reason = null,
    uint? RowVersion = null);

public sealed record TaskActionRequest(uint? RowVersion = null);

public sealed record ReasonRequest(
    [Required, StringLength(2000)] string Reason,
    uint? RowVersion = null);

public sealed record RejectTaskRequest(
    [Required, StringLength(2000)] string Reason,
    uint? RowVersion = null);

public sealed record RejectAssignmentRequest([Required, StringLength(2000)] string Reason);

public sealed record AssignmentRejectionDto(
    int Id,
    int ProjectId,
    int TaskId,
    string TaskTitle,
    int UserId,
    string UserName,
    string Reason,
    AssignmentRejectionStatus Status,
    DateTime CreatedAt,
    int? HandledBy,
    DateTime? HandledAt,
    uint RowVersion);

public sealed record HandleRejectionRequest(bool UnassignEmployee = false, uint? RowVersion = null);

public sealed record AddDependencyRequest(int PredecessorTaskId);

public class TaskQuery : PaginationParams
{
    public ProjectTaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public bool? Overdue { get; set; }
    public string? Search { get; set; }
    public DateTime? DueFrom { get; set; }
    public DateTime? DueTo { get; set; }

    /// <summary>Only used by managers/leaders. Employees are always limited to their own tasks.</summary>
    public int? AssigneeId { get; set; }
}

public sealed record TaskHistoryItemDto(
    int Id,
    int ChangedBy,
    string ChangedByName,
    ProjectTaskStatus? OldStatus,
    ProjectTaskStatus NewStatus,
    string? Reason,
    DateTime ChangedAt);

public sealed record TaskReviewDto(
    int Id,
    int ReviewerUserId,
    string ReviewerName,
    ReviewDecision Decision,
    string? Reason,
    DateTime ReviewedAt);

public sealed record TaskHistoryDto(
    IReadOnlyList<TaskHistoryItemDto> StatusHistory,
    IReadOnlyList<TaskReviewDto> Reviews);

public sealed record CommentDto(int Id, int TaskId, int UserId, string UserFullName, string Content, DateTime CreatedAt);

public sealed record CreateCommentRequest([Required, StringLength(4000)] string Content);

public sealed record AttachmentDto(
    int Id,
    int TaskId,
    int UploadedBy,
    string UploadedByName,
    string FileName,
    string? ContentType,
    long? FileSize,
    DateTime UploadedAt);

/// <summary>A file opened for download. The caller owns (and disposes) the stream.</summary>
public sealed record AttachmentDownload(Stream Content, string FileName, string ContentType);
