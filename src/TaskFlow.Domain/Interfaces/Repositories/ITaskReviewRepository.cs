using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskReviewRepository : IGenericRepository<TaskReview>
{
    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<TaskReview>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default);
}
