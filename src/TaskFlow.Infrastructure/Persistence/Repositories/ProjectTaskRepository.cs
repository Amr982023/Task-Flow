using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class ProjectTaskRepository : GenericRepository<ProjectTask>, IProjectTaskRepository
{
    public ProjectTaskRepository(AppDbContext context) : base(context)
    {
    }

    // Soft-deleted tasks are removed from every query by the global query filter.

    public Task<ProjectTask?> GetWithAssigneesAsync(int taskId, CancellationToken cancellationToken = default)
        => Set.Include(t => t.Assignees).FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

    public async Task<PagedData<TaskListItemReadModel>> GetPagedListAsync(
        ProjectTaskFilter filter,
        int pageNumber,
        int pageSize,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var query = Context.Tasks.AsNoTracking().AsQueryable();

        if (filter.ProjectId is { } projectId) query = query.Where(t => t.ProjectId == projectId);
        if (filter.AssigneeUserId is { } assigneeId) query = query.Where(t => t.Assignees.Any(a => a.UserId == assigneeId));
        if (filter.Status is { } status) query = query.Where(t => t.Status == status);
        if (filter.Priority is { } priority) query = query.Where(t => t.Priority == priority);
        if (filter.DueFrom is { } dueFrom) query = query.Where(t => t.DueDate >= dueFrom);
        if (filter.DueTo is { } dueTo) query = query.Where(t => t.DueDate <= dueTo);

        if (filter.Overdue == true)
            query = query.Where(t => t.DueDate != null && t.DueDate < utcNow
                                     && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled);
        else if (filter.Overdue == false)
            query = query.Where(t => t.DueDate == null || t.DueDate >= utcNow
                                     || t.Status == ProjectTaskStatus.Completed || t.Status == ProjectTaskStatus.Cancelled);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = QueryHelpers.ContainsPattern(filter.Search);
            query = query.Where(t => EF.Functions.ILike(t.Title, pattern));
        }

        var total = await query.CountAsync(cancellationToken);

        // Open tasks first (soonest due date first), finished ones last.
        var rows = await query
            .OrderBy(t => t.Status == ProjectTaskStatus.Completed || t.Status == ProjectTaskStatus.Cancelled)
            .ThenBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                t.Id,
                t.ProjectId,
                ProjectName = t.Project.Name,
                t.Title,
                t.Priority,
                t.Status,
                t.DueDate,
                IsOverdue = t.DueDate != null && t.DueDate < utcNow
                            && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled,
                t.CreatedBy,
                t.CreatedAt,
                Assignees = Context.Users
                    .Where(u => Context.TaskAssignees.Any(a => a.TaskId == t.Id && a.UserId == u.Id))
                    .OrderBy(u => u.FullName)
                    .Select(u => new { u.Id, u.FullName })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new TaskListItemReadModel(
                r.Id, r.ProjectId, r.ProjectName, r.Title, r.Priority, r.Status, r.DueDate, r.IsOverdue,
                r.CreatedBy, r.CreatedAt,
                r.Assignees.Select(a => new UserSummaryReadModel(a.Id, a.FullName)).ToList()))
            .ToList();

        return new PagedData<TaskListItemReadModel>(items, total);
    }

    public async Task<IReadOnlyList<TaskStatusCountReadModel>> GetStatusCountsAsync(
        int? projectId, int? assigneeUserId, CancellationToken cancellationToken = default)
    {
        var rows = await Scope(projectId, assigneeUserId)
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // Every status is returned (with zero when there is no task) so charts always have the same shape.
        return Enum.GetValues<ProjectTaskStatus>()
            .Select(s => new TaskStatusCountReadModel(s, rows.FirstOrDefault(r => r.Status == s)?.Count ?? 0))
            .ToList();
    }

    public async Task<IReadOnlyList<TaskPriorityCountReadModel>> GetPriorityCountsAsync(
        int? projectId, int? assigneeUserId, CancellationToken cancellationToken = default)
    {
        var rows = await Scope(projectId, assigneeUserId)
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return Enum.GetValues<TaskPriority>()
            .Select(p => new TaskPriorityCountReadModel(p, rows.FirstOrDefault(r => r.Priority == p)?.Count ?? 0))
            .ToList();
    }

    public Task<int> CountOverdueAsync(
        int? projectId, int? assigneeUserId, DateTime utcNow, CancellationToken cancellationToken = default)
        => Scope(projectId, assigneeUserId).CountAsync(
            t => t.DueDate != null && t.DueDate < utcNow
                 && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled,
            cancellationToken);

    public async Task<IReadOnlyList<ProjectProgressReadModel>> GetProjectsProgressAsync(
        IReadOnlyCollection<int>? projectIds, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var ids = projectIds?.ToList();

        var projectQuery = Context.Projects.AsNoTracking().AsQueryable();
        var taskQuery = Context.Tasks.AsNoTracking().AsQueryable();

        if (ids is not null)
        {
            projectQuery = projectQuery.Where(p => ids.Contains(p.Id));
            taskQuery = taskQuery.Where(t => ids.Contains(t.ProjectId));
        }

        var projects = await projectQuery.OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync(cancellationToken);

        var counts = await taskQuery
            .GroupBy(t => t.ProjectId)
            .Select(g => new
            {
                ProjectId = g.Key,
                Total = g.Count(),
                Completed = g.Count(t => t.Status == ProjectTaskStatus.Completed),
                Cancelled = g.Count(t => t.Status == ProjectTaskStatus.Cancelled),
                Overdue = g.Count(t => t.DueDate != null && t.DueDate < utcNow
                                       && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled)
            })
            .ToListAsync(cancellationToken);

        var byProject = counts.ToDictionary(c => c.ProjectId);

        // Projects without tasks are included with zeros.
        return projects
            .Select(p => byProject.TryGetValue(p.Id, out var c)
                ? new ProjectProgressReadModel(p.Id, p.Name, c.Total, c.Completed, c.Cancelled, c.Overdue)
                : new ProjectProgressReadModel(p.Id, p.Name, 0, 0, 0, 0))
            .ToList();
    }

    public async Task<IReadOnlyList<EmployeeCompletionReadModel>> GetEmployeeCompletionAsync(
        int? projectId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        var assignments =
            from a in Context.TaskAssignees.AsNoTracking()
            join t in Context.Tasks.AsNoTracking() on a.TaskId equals t.Id
            join u in Context.Users.AsNoTracking() on a.UserId equals u.Id
            where projectId == null || t.ProjectId == projectId
            select new { u.Id, u.FullName, t.Status, t.CompletedAt };

        var rows = await assignments
            .GroupBy(x => new { x.Id, x.FullName })
            .Select(g => new
            {
                UserId = g.Key.Id,
                g.Key.FullName,
                Completed = g.Count(x => x.Status == ProjectTaskStatus.Completed
                                         && (from == null || x.CompletedAt >= from)
                                         && (to == null || x.CompletedAt <= to)),
                Open = g.Count(x => x.Status != ProjectTaskStatus.Completed && x.Status != ProjectTaskStatus.Cancelled)
            })
            .OrderByDescending(x => x.Completed)
            .ThenBy(x => x.FullName)
            .ToListAsync(cancellationToken);

        return rows.Select(r => new EmployeeCompletionReadModel(r.UserId, r.FullName, r.Completed, r.Open)).ToList();
    }

    public Task<bool> AnyForProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => Context.Tasks.IgnoreQueryFilters().AnyAsync(t => t.ProjectId == projectId, cancellationToken);

    public async Task<IReadOnlyList<ProjectTask>> GetDueSoonNeedingNotificationAsync(
        DateTime utcNow, TimeSpan window, int batchSize, CancellationToken cancellationToken = default)
    {
        var until = utcNow.Add(window);

        return await Set
            .Include(t => t.Assignees)
            .Where(t => t.DueDate != null && t.DueDate > utcNow && t.DueDate <= until
                        && t.DueSoonNotifiedAt == null
                        && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectTask>> GetOverdueNeedingNotificationAsync(
        DateTime utcNow, int batchSize, CancellationToken cancellationToken = default)
        => await Set
            .Include(t => t.Assignees)
            .Where(t => t.DueDate != null && t.DueDate < utcNow
                        && t.OverdueNotifiedAt == null
                        && t.Status != ProjectTaskStatus.Completed && t.Status != ProjectTaskStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    private IQueryable<ProjectTask> Scope(int? projectId, int? assigneeUserId)
    {
        var query = Context.Tasks.AsNoTracking().AsQueryable();
        if (projectId is { } p) query = query.Where(t => t.ProjectId == p);
        if (assigneeUserId is { } a) query = query.Where(t => t.Assignees.Any(x => x.UserId == a));
        return query;
    }
}
