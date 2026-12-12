using TaskFlow.Domain.Entities;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskCommentRepository : IGenericRepository<TaskComment>
{
    /// <summary>Comments of a task with the author's name, oldest first.</summary>
    Task<PagedData<TaskCommentReadModel>> GetPagedByTaskAsync(
        int taskId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
