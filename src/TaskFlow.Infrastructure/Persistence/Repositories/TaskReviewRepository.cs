using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskReviewRepository : GenericRepository<TaskReview>, ITaskReviewRepository
{
    public TaskReviewRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<TaskReview>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(r => r.TaskId == taskId).OrderByDescending(r => r.ReviewedAt).ToListAsync(cancellationToken);
}
