using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskCommentRepository : GenericRepository<TaskComment>, ITaskCommentRepository
{
    public TaskCommentRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<PagedData<TaskCommentReadModel>> GetPagedByTaskAsync(
        int taskId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Where(c => c.TaskId == taskId);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Join(Context.Users, c => c.UserId, u => u.Id,
                (c, u) => new { c.Id, c.TaskId, c.UserId, u.FullName, c.Content, c.CreatedAt })
            .ToListAsync(cancellationToken);

        // Join can reorder rows, so the order is applied again on the page that was loaded.
        var items = rows
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Select(r => new TaskCommentReadModel(r.Id, r.TaskId, r.UserId, r.FullName, r.Content, r.CreatedAt))
            .ToList();

        return new PagedData<TaskCommentReadModel>(items, total);
    }
}
