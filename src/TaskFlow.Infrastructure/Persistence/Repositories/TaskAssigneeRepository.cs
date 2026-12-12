using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskAssigneeRepository : ITaskAssigneeRepository
{
    private readonly AppDbContext _context;

    public TaskAssigneeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskAssignee>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default)
        => await _context.TaskAssignees.Where(a => a.TaskId == taskId).ToListAsync(cancellationToken);

    public Task<bool> IsAssignedAsync(int taskId, int userId, CancellationToken cancellationToken = default)
        => _context.TaskAssignees.AnyAsync(a => a.TaskId == taskId && a.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<ProjectTask>> GetOpenTasksAssignedToAsync(
        int projectId, int userId, CancellationToken cancellationToken = default)
        => await OpenTasksAssignedTo(projectId, userId).ToListAsync(cancellationToken);

    public Task<int> CountOpenTasksAssignedToAsync(int projectId, int userId, CancellationToken cancellationToken = default)
        => OpenTasksAssignedTo(projectId, userId).CountAsync(cancellationToken);

    public Task AddRangeAsync(IEnumerable<TaskAssignee> assignees, CancellationToken cancellationToken = default)
        => _context.TaskAssignees.AddRangeAsync(assignees, cancellationToken);

    public void RemoveRange(IEnumerable<TaskAssignee> assignees) => _context.TaskAssignees.RemoveRange(assignees);

    // "Open" = not completed, not cancelled (deleted tasks are removed by the global query filter).
    private IQueryable<ProjectTask> OpenTasksAssignedTo(int projectId, int userId)
        => _context.Tasks.Where(t => t.ProjectId == projectId
                                     && t.Status != ProjectTaskStatus.Completed
                                     && t.Status != ProjectTaskStatus.Cancelled
                                     && _context.TaskAssignees.Any(a => a.TaskId == t.Id && a.UserId == userId));
}
