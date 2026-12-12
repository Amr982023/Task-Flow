using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IActivityLogRepository : IGenericRepository<ActivityLog>
{
    /// <summary>Newest first.</summary>
    Task<PagedData<ActivityLog>> SearchAsync(
        ActivityLogFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
