using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

/// <summary>Builds the full task view (assignees, predecessors, dependents). Shared by the task services.</summary>
public sealed class TaskDetailsBuilder
{
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _time;

    public TaskDetailsBuilder(IUnitOfWork uow, TimeProvider time)
    {
        _uow = uow;
        _time = time;
    }

    public async Task<TaskDetailsDto> BuildAsync(ProjectTask task, string projectName, CancellationToken cancellationToken = default)
    {
        var assigneeRows = await _uow.TaskAssignees.GetByTaskAsync(task.Id, cancellationToken);
        var dependencyRows = await _uow.TaskDependencies.GetByTaskAsync(task.ProjectId, task.Id, cancellationToken);

        var predecessorIds = dependencyRows.Where(d => d.DependentTaskId == task.Id).Select(d => d.PredecessorTaskId).ToList();
        var dependentIds = dependencyRows.Where(d => d.PredecessorTaskId == task.Id).Select(d => d.DependentTaskId).ToList();

        var userIds = assigneeRows.Select(a => a.UserId).Append(task.CreatedBy).Distinct().ToList();
        var users = (await _uow.Users.GetByIdsAsync(userIds, cancellationToken)).ToDictionary(u => u.Id);

        var relatedIds = predecessorIds.Concat(dependentIds).Distinct().ToList();
        var related = relatedIds.Count == 0
            ? new Dictionary<int, ProjectTask>()
            : (await _uow.Tasks.FindAsync(t => relatedIds.Contains(t.Id), cancellationToken)).ToDictionary(t => t.Id);

        TaskRelatedDto ToRelated(int id) => related.TryGetValue(id, out var t)
            ? new TaskRelatedDto(t.Id, t.Title, t.Status)
            : new TaskRelatedDto(id, "(deleted task)", Domain.Enums.ProjectTaskStatus.Cancelled);

        var assignees = assigneeRows
            .Select(a => new AssigneeDto(a.UserId, users.TryGetValue(a.UserId, out var u) ? u.FullName : "Unknown"))
            .OrderBy(a => a.FullName)
            .ToList();

        var now = _time.GetUtcNow().UtcDateTime;

        return new TaskDetailsDto(
            task.Id,
            task.ProjectId,
            projectName,
            task.Title,
            task.Description,
            task.Priority,
            task.Status,
            task.DueDate,
            task.IsOverdue(now),
            task.CompletedAt,
            task.CreatedBy,
            users.TryGetValue(task.CreatedBy, out var creator) ? creator.FullName : "Unknown",
            task.CreatedAt,
            task.UpdatedAt,
            task.RowVersion,
            assignees,
            predecessorIds.Select(ToRelated).ToList(),
            dependentIds.Select(ToRelated).ToList());
    }
}
