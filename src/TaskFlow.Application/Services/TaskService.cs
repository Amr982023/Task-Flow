using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class TaskService : TaskServiceBase, ITaskService
{
    private readonly IActivityLogger _activityLogger;
    private readonly INotificationPublisher _notifications;
    private readonly TaskDetailsBuilder _builder;

    public TaskService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IActivityLogger activityLogger,
        INotificationPublisher notifications,
        TaskDetailsBuilder builder)
        : base(uow, currentUser, timeProvider, access)
    {
        _activityLogger = activityLogger;
        _notifications = notifications;
        _builder = builder;
    }

    public async Task<Result<TaskDetailsDto>> CreateAsync(
        int projectId, CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var context = await Access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        var ctx = context.Value;
        if (!ctx.CanManageTasks) return ProjectMemberErrors.InsufficientRole;

        // Tasks can only be created in an active project that has a Project Manager.
        if (!ctx.IsActive) return ProjectErrors.NotActive;
        if (!ctx.HasManager) return ProjectErrors.NoProjectManager;

        var assigneeIds = request.AssigneeIds?.Distinct().ToList() ?? new List<int>();
        if (assigneeIds.Count > 0
            && !await Uow.ProjectMembers.AreAllActiveMembersAsync(projectId, assigneeIds, ProjectRole.Employee, cancellationToken))
            return ProjectTaskErrors.AssigneeNotMember;

        var now = UtcNow;
        var created = ProjectTask.Create(projectId, request.Title, request.Description, request.Priority, request.DueDate, ctx.UserId, now);
        if (created.IsFailure) return created.Error;
        var task = created.Value;

        return await Uow.ExecuteInTransactionAsync<Result<TaskDetailsDto>>(async () =>
        {
            await Uow.Tasks.AddAsync(task, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken); // the new Id is needed by the rows below

            await Uow.TaskStatusHistory.AddAsync(
                TaskStatusHistory.Create(task.Id, ctx.UserId, null, ProjectTaskStatus.Created, null, now), cancellationToken);

            if (assigneeIds.Count > 0)
            {
                await Uow.TaskAssignees.AddRangeAsync(
                    assigneeIds.Select(id => TaskAssignee.Create(projectId, task.Id, id, now)), cancellationToken);

                var assigned = task.OnAssigned(now);
                if (assigned.IsFailure) return assigned.Error;

                await Uow.TaskStatusHistory.AddAsync(
                    TaskStatusHistory.Create(task.Id, ctx.UserId, ProjectTaskStatus.Created, ProjectTaskStatus.Assigned, null, now),
                    cancellationToken);

                await _notifications.PublishAsync(
                    assigneeIds,
                    NotificationType.TaskAssigned,
                    "New task assigned",
                    $"You were assigned to \"{task.Title}\" in \"{ctx.Name}\".",
                    projectId, task.Id, ctx.UserId, cancellationToken);
            }

            await Uow.SaveChangesAsync(cancellationToken);
            return await _builder.BuildAsync(task, ctx.Name, cancellationToken);
        }, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> GetAsync(int taskId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        return await _builder.BuildAsync(loaded.Value.Task, loaded.Value.Project.Name, cancellationToken);
    }

    public async Task<Result<PagedResult<TaskListItemDto>>> ListByProjectAsync(
        int projectId, TaskQuery query, CancellationToken cancellationToken = default)
    {
        var context = await Access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        // An Employee only sees his own tasks; managers and leaders may filter by any assignee.
        var ctx = context.Value;
        int? assigneeId = ctx.IsEmployee ? ctx.UserId : query.AssigneeId;

        return await ListAsync(new ProjectTaskFilter(
            projectId, assigneeId, query.Status, query.Priority, query.Overdue, query.Search,
            query.DueFrom.ToUtc(), query.DueTo.ToUtc()), query, cancellationToken);
    }

    public async Task<Result<PagedResult<TaskListItemDto>>> ListMineAsync(TaskQuery query, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        return await ListAsync(new ProjectTaskFilter(
            null, userId.Value, query.Status, query.Priority, query.Overdue, query.Search,
            query.DueFrom.ToUtc(), query.DueTo.ToUtc()), query, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> UpdateAsync(int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.CanManageTasks) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(tc.Task, rowVersion);

        var updated = tc.Task.UpdateDetails(request.Title, request.Description, request.Priority, request.DueDate, UtcNow);
        if (updated.IsFailure) return updated.Error;

        await Uow.SaveChangesAsync(cancellationToken);
        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> ChangeAssigneesAsync(
        int taskId, ChangeAssigneesRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        var task = tc.Task;
        if (!tc.Project.CanManageTasks) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        // Completed (and cancelled) tasks cannot be reassigned.
        var guard = task.EnsureModifiable();
        if (guard.IsFailure) return guard.Error;

        var newIds = request.UserIds.Distinct().ToList();
        if (newIds.Count == 0) return ProjectTaskErrors.NoAssignees;

        if (!await Uow.ProjectMembers.AreAllActiveMembersAsync(task.ProjectId, newIds, ProjectRole.Employee, cancellationToken))
            return ProjectTaskErrors.AssigneeNotMember;

        var current = await Uow.TaskAssignees.GetByTaskAsync(task.Id, cancellationToken);
        var currentIds = current.Select(a => a.UserId).ToList();
        var toAdd = newIds.Where(id => !currentIds.Contains(id)).ToList();
        var toRemove = current.Where(a => !newIds.Contains(a.UserId)).ToList();

        if (toAdd.Count == 0 && toRemove.Count == 0)
            return await _builder.BuildAsync(task, tc.Project.Name, cancellationToken);

        // Changing existing assignees needs a reason; the first assignment does not.
        if (currentIds.Count > 0 && string.IsNullOrWhiteSpace(request.Reason))
            return ProjectTaskErrors.ReasonRequired;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(task, rowVersion);

        var now = UtcNow;
        var oldStatus = task.Status;

        Uow.TaskAssignees.RemoveRange(toRemove);
        await Uow.TaskAssignees.AddRangeAsync(
            toAdd.Select(id => TaskAssignee.Create(task.ProjectId, task.Id, id, now)), cancellationToken);

        // Created -> Assigned the first time; otherwise the status stays unchanged.
        var assigned = task.OnAssigned(now);
        if (assigned.IsFailure) return assigned.Error;

        // Touch the task row so a concurrent change to the same task is detected by the RowVersion.
        task.MarkUpdated(now);

        if (task.Status != oldStatus)
            await Uow.TaskStatusHistory.AddAsync(
                TaskStatusHistory.Create(task.Id, tc.Project.UserId, oldStatus, task.Status, null, now), cancellationToken);

        await _activityLogger.LogAsync(ActivityAction.AssigneesChanged, task.ProjectId, task.Id,
            new { previousAssigneeIds = currentIds, newAssigneeIds = newIds },
            request.Reason, cancellationToken: cancellationToken);

        await _notifications.PublishAsync(
            toAdd, NotificationType.TaskAssigned, "New task assigned",
            $"You were assigned to \"{task.Title}\" in \"{tc.Project.Name}\".",
            task.ProjectId, task.Id, tc.Project.UserId, cancellationToken);

        await _notifications.PublishAsync(
            toRemove.Select(a => a.UserId), NotificationType.AssigneesChanged, "Task reassigned",
            $"You are no longer assigned to \"{task.Title}\" in \"{tc.Project.Name}\".",
            task.ProjectId, task.Id, tc.Project.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        return await _builder.BuildAsync(task, tc.Project.Name, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> CancelAsync(int taskId, ReasonRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.CanManageTasks) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(tc.Task, rowVersion);

        var now = UtcNow;
        var oldStatus = tc.Task.Status;

        var cancelled = tc.Task.Cancel(request.Reason, now);
        if (cancelled.IsFailure) return cancelled.Error;

        await Uow.TaskStatusHistory.AddAsync(
            TaskStatusHistory.Create(tc.Task.Id, tc.Project.UserId, oldStatus, ProjectTaskStatus.Cancelled, request.Reason, now),
            cancellationToken);

        await _activityLogger.LogAsync(ActivityAction.TaskCancelled, tc.Task.ProjectId, tc.Task.Id,
            new { tc.Task.Title }, request.Reason, cancellationToken: cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int taskId, ReasonRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return Result.Failure(loaded.Error);

        var tc = loaded.Value;
        if (!tc.Project.CanManageTasks) return Result.Failure(ProjectMemberErrors.InsufficientRole);
        if (!tc.Project.IsActive) return Result.Failure(ProjectErrors.NotActive);

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(tc.Task, rowVersion);

        // Soft delete: the reason, the actor and the time are recorded on the task and in the activity log.
        var deleted = tc.Task.SoftDelete(tc.Project.UserId, request.Reason, UtcNow);
        if (deleted.IsFailure) return deleted;

        await _activityLogger.LogAsync(ActivityAction.TaskDeleted, tc.Task.ProjectId, tc.Task.Id,
            new { tc.Task.Title }, request.Reason, cancellationToken: cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<TaskHistoryDto>> GetHistoryAsync(int taskId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var history = await Uow.TaskStatusHistory.GetByTaskAsync(taskId, cancellationToken);
        var reviews = await Uow.TaskReviews.GetByTaskAsync(taskId, cancellationToken);

        var names = await GetUserNamesAsync(
            history.Select(h => h.ChangedBy).Concat(reviews.Select(r => r.ReviewerUserId)), cancellationToken);

        return new TaskHistoryDto(
            history.Select(h => new TaskHistoryItemDto(
                h.Id, h.ChangedBy, NameOf(names, h.ChangedBy), h.OldStatus, h.NewStatus, h.Reason, h.ChangedAt)).ToList(),
            reviews.Select(r => new TaskReviewDto(
                r.Id, r.ReviewerUserId, NameOf(names, r.ReviewerUserId), r.Decision, r.Reason, r.ReviewedAt)).ToList());
    }

    private async Task<Result<PagedResult<TaskListItemDto>>> ListAsync(
        ProjectTaskFilter filter, TaskQuery query, CancellationToken cancellationToken)
    {
        var page = await Uow.Tasks.GetPagedListAsync(filter, query.PageNumber, query.PageSize, UtcNow, cancellationToken);

        return new PagedResult<TaskListItemDto>(
            page.Items.Select(t => t.ToDto()).ToList(), query.PageNumber, query.PageSize, page.TotalCount);
    }
}
