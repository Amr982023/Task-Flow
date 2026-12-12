using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IProjectRepository : IGenericRepository<Project>
{
    /// <summary>Pass memberUserId to list only the projects where that user is an active member (null = all projects, Admin).</summary>
    Task<PagedData<ProjectListItemReadModel>> GetPagedListAsync(
        ProjectFilter filter,
        int? memberUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
