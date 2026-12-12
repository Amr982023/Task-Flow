using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class ProjectRepository : GenericRepository<Project>, IProjectRepository
{
    public ProjectRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<PagedData<ProjectListItemReadModel>> GetPagedListAsync(
        ProjectFilter filter,
        int? memberUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Project> query = Set.AsNoTracking();

        if (memberUserId is { } userId)
            query = query.Where(p => Context.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId && m.IsActive));

        if (filter.Status is { } status) query = query.Where(p => p.Status == status);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = QueryHelpers.ContainsPattern(filter.Search);
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern));
        }

        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Status,
                p.StartDate,
                p.EndDate,
                ManagerName = Context.ProjectMembers
                    .Where(m => m.ProjectId == p.Id && m.IsActive && m.Role == ProjectRole.ProjectManager)
                    .Join(Context.Users, m => m.UserId, u => u.Id, (m, u) => u.FullName)
                    .FirstOrDefault(),
                MemberCount = Context.ProjectMembers.Count(m => m.ProjectId == p.Id && m.IsActive),
                TaskCount = Context.Tasks.Count(t => t.ProjectId == p.Id)
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new ProjectListItemReadModel(r.Id, r.Name, r.Status, r.StartDate, r.EndDate, r.ManagerName, r.MemberCount, r.TaskCount))
            .ToList();

        return new PagedData<ProjectListItemReadModel>(items, total);
    }
}
