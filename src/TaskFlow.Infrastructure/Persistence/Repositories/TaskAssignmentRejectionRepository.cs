using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskAssignmentRejectionRepository : GenericRepository<TaskAssignmentRejection>, ITaskAssignmentRejectionRepository
{
    public TaskAssignmentRejectionRepository(AppDbContext context) : base(context)
    {
    }

    public Task<bool> HasPendingAsync(int taskId, int userId, CancellationToken cancellationToken = default)
        => Set.AnyAsync(r => r.TaskId == taskId && r.UserId == userId && r.Status == AssignmentRejectionStatus.Pending, cancellationToken);

    public async Task<PagedData<TaskAssignmentRejection>> GetPendingByProjectAsync(
        int projectId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Where(r => r.ProjectId == projectId && r.Status == AssignmentRejectionStatus.Pending);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedData<TaskAssignmentRejection>(items, total);
    }
}
