using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IProjectTaskRepository : IGenericRepository<ProjectTask>
{
    /// <summary>Tracked task with its assignees loaded.</summary>
    Task<ProjectTask?> GetWithAssigneesAsync(int taskId, CancellationToken cancellationToken = default);

    /// <summary>Task lists, "my tasks" and the overdue list (filter.Overdue = true).</summary>
    Task<PagedData<TaskListItemReadModel>> GetPagedListAsync(
        ProjectTaskFilter filter,
        int pageNumber,
        int pageSize,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    // ----- dashboards and reports (null filters mean "everything the caller may see") -----

    Task<IReadOnlyList<TaskStatusCountReadModel>> GetStatusCountsAsync(
        int? projectId, int? assigneeUserId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskPriorityCountReadModel>> GetPriorityCountsAsync(
        int? projectId, int? assigneeUserId, CancellationToken cancellationToken = default);

    Task<int> CountOverdueAsync(
        int? projectId, int? assigneeUserId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Progress per project. Pass null to include every project (Admin).</summary>
    Task<IReadOnlyList<ProjectProgressReadModel>> GetProjectsProgressAsync(
        IReadOnlyCollection<int>? projectIds, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeCompletionReadModel>> GetEmployeeCompletionAsync(
        int? projectId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);

    // ----- rules and background jobs -----

    /// <summary>True if the project has any task row (even soft-deleted ones). Used by the project deletion rule.</summary>
    Task<bool> AnyForProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>Open tasks whose due date falls inside the window and that were not notified yet (tracked, assignees loaded).</summary>
    Task<IReadOnlyList<ProjectTask>> GetDueSoonNeedingNotificationAsync(
        DateTime utcNow, TimeSpan window, int batchSize, CancellationToken cancellationToken = default);

    /// <summary>Open tasks that are past their due date and were not notified yet (tracked, assignees loaded).</summary>
    Task<IReadOnlyList<ProjectTask>> GetOverdueNeedingNotificationAsync(
        DateTime utcNow, int batchSize, CancellationToken cancellationToken = default);
}
