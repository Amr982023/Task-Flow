using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Filters;

public sealed record ProjectTaskFilter(
    int? ProjectId = null,
    int? AssigneeUserId = null,
    ProjectTaskStatus? Status = null,
    TaskPriority? Priority = null,
    bool? Overdue = null,
    string? Search = null,
    DateTime? DueFrom = null,
    DateTime? DueTo = null);
