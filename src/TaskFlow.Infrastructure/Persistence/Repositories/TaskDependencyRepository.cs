using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskDependencyRepository : ITaskDependencyRepository
{
    private readonly AppDbContext _context;

    public TaskDependencyRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<TaskDependency?> GetAsync(int projectId, int predecessorTaskId, int dependentTaskId, CancellationToken cancellationToken = default)
        => _context.TaskDependencies.FirstOrDefaultAsync(
            d => d.ProjectId == projectId
                 && d.PredecessorTaskId == predecessorTaskId
                 && d.DependentTaskId == dependentTaskId,
            cancellationToken);

    public async Task<IReadOnlyList<TaskDependency>> GetByTaskAsync(int projectId, int taskId, CancellationToken cancellationToken = default)
        => await _context.TaskDependencies
            .AsNoTracking()
            .Where(d => d.ProjectId == projectId && (d.PredecessorTaskId == taskId || d.DependentTaskId == taskId))
            .ToListAsync(cancellationToken);

    public Task<bool> HasIncompletePredecessorsAsync(int projectId, int taskId, CancellationToken cancellationToken = default)
        => _context.TaskDependencies
            .Where(d => d.ProjectId == projectId && d.DependentTaskId == taskId)
            .Join(_context.Tasks, d => d.PredecessorTaskId, t => t.Id, (d, t) => t.Status) // deleted predecessors are filtered out
            .AnyAsync(status => status != ProjectTaskStatus.Completed, cancellationToken);

    public async Task<bool> WouldCreateCycleAsync(
        int projectId, int predecessorTaskId, int dependentTaskId, CancellationToken cancellationToken = default)
    {
        // One lock per project until the surrounding transaction ends: two requests that could create a cycle
        // together are serialized, so the second one sees the first one's edge.
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({projectId})", cancellationToken);

        // Adding predecessor -> dependent creates a cycle when the predecessor can already be reached
        // by following the dependency edges starting from the dependent task.
        var hits = await _context.Database.SqlQuery<int>($@"
            WITH RECURSIVE reachable(task_id) AS (
                SELECT dependent_task_id
                FROM task_dependencies
                WHERE project_id = {projectId} AND predecessor_task_id = {dependentTaskId}
                UNION
                SELECT d.dependent_task_id
                FROM task_dependencies d
                JOIN reachable r ON d.predecessor_task_id = r.task_id
                WHERE d.project_id = {projectId}
            )
            SELECT COUNT(*)::int AS ""Value"" FROM reachable WHERE task_id = {predecessorTaskId}")
            .FirstAsync(cancellationToken);

        return hits > 0;
    }

    public async Task AddAsync(TaskDependency dependency, CancellationToken cancellationToken = default)
        => await _context.TaskDependencies.AddAsync(dependency, cancellationToken);

    public void Remove(TaskDependency dependency) => _context.TaskDependencies.Remove(dependency);
}
