using TaskFlow.Domain.Entities;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IProjectExtensionRequestRepository : IGenericRepository<ProjectExtensionRequest>
{
    Task<IReadOnlyList<ProjectExtensionRequest>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default);

    Task<bool> HasPendingAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>Pending requests across all projects, for the Admin to decide.</summary>
    Task<PagedData<ProjectExtensionRequest>> GetPendingAsync(
        int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
