using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskStatusHistoryRepository : IGenericRepository<TaskStatusHistory>
{
    /// <summary>Oldest first (timeline order).</summary>
    Task<IReadOnlyList<TaskStatusHistory>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default);
}
