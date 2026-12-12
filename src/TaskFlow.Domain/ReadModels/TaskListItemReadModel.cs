using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.ReadModels;

public sealed record TaskListItemReadModel(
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
    IReadOnlyList<UserSummaryReadModel> Assignees);
