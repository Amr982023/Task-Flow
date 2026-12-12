using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskStatusHistoryRepository : GenericRepository<TaskStatusHistory>, ITaskStatusHistoryRepository
{
    public TaskStatusHistoryRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<TaskStatusHistory>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(h => h.TaskId == taskId).OrderBy(h => h.ChangedAt).ThenBy(h => h.Id).ToListAsync(cancellationToken);
}
