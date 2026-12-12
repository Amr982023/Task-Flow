using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskDependencyRepository
{
    Task<TaskDependency?> GetAsync(int projectId, int predecessorTaskId, int dependentTaskId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskDependency>> GetByTaskAsync(int projectId, int taskId, CancellationToken cancellationToken = default);

    /// <summary>True if at least one predecessor of the task is not Completed (Finish-to-Start rule).</summary>
    Task<bool> HasIncompletePredecessorsAsync(int projectId, int taskId, CancellationToken cancellationToken = default);

    /// <summary>
    /// True if adding predecessor -> dependent would create a cycle,
    /// i.e. the predecessor is already reachable from the dependent. Implemented with a recursive query.
    /// </summary>
    Task<bool> WouldCreateCycleAsync(int projectId, int predecessorTaskId, int dependentTaskId, CancellationToken cancellationToken = default);

    Task AddAsync(TaskDependency dependency, CancellationToken cancellationToken = default);

    void Remove(TaskDependency dependency);
}
