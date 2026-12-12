using TaskFlow.Domain.Entities;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskAssignmentRejectionRepository : IGenericRepository<TaskAssignmentRejection>
{
    Task<bool> HasPendingAsync(int taskId, int userId, CancellationToken cancellationToken = default);

    Task<PagedData<TaskAssignmentRejection>> GetPendingByProjectAsync(
        int projectId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
