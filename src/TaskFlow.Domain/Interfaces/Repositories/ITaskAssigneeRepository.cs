using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskAssigneeRepository
{
    Task<IReadOnlyList<TaskAssignee>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default);

    Task<bool> IsAssignedAsync(int taskId, int userId, CancellationToken cancellationToken = default);

    /// <summary>Open (not completed, not cancelled, not deleted) tasks assigned to the user inside one project.</summary>
    Task<IReadOnlyList<ProjectTask>> GetOpenTasksAssignedToAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    Task<int> CountOpenTasksAssignedToAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<TaskAssignee> assignees, CancellationToken cancellationToken = default);

    void RemoveRange(IEnumerable<TaskAssignee> assignees);
}
