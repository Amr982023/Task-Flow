using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class ProjectExtensionRequestRepository : GenericRepository<ProjectExtensionRequest>, IProjectExtensionRequestRepository
{
    public ProjectExtensionRequestRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProjectExtensionRequest>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(r => r.ProjectId == projectId).OrderByDescending(r => r.RequestedAt).ToListAsync(cancellationToken);

    public Task<bool> HasPendingAsync(int projectId, CancellationToken cancellationToken = default)
        => Set.AnyAsync(r => r.ProjectId == projectId && r.Status == ExtensionRequestStatus.Pending, cancellationToken);

    public async Task<PagedData<ProjectExtensionRequest>> GetPendingAsync(
        int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Where(r => r.Status == ExtensionRequestStatus.Pending);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(r => r.RequestedAt)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedData<ProjectExtensionRequest>(items, total);
    }
}
