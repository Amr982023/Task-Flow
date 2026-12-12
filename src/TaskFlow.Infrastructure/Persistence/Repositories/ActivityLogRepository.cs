using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class ActivityLogRepository : GenericRepository<ActivityLog>, IActivityLogRepository
{
    public ActivityLogRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<PagedData<ActivityLog>> SearchAsync(
        ActivityLogFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().AsQueryable();

        if (filter.ProjectId is { } projectId) query = query.Where(l => l.ProjectId == projectId);
        if (filter.TaskId is { } taskId) query = query.Where(l => l.TaskId == taskId);
        if (filter.ActorUserId is { } actorId) query = query.Where(l => l.ActorUserId == actorId);
        if (filter.Action is { } action) query = query.Where(l => l.Action == action);
        if (filter.From is { } from) query = query.Where(l => l.CreatedAt >= from);
        if (filter.To is { } to) query = query.Where(l => l.CreatedAt <= to);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedData<ActivityLog>(items, total);
    }
}
