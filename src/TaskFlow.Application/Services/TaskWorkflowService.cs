using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

/// <summary>The task lifecycle actions: start, submit, review, and the employee's rejection of an assignment.</summary>
public sealed class TaskWorkflowService : TaskServiceBase, ITaskWorkflowService
{
    private static readonly Error CannotRejectNow = Error.Conflict(
        "Task.CannotRejectNow",
        "An assignment can only be rejected before the task is submitted for review.");

    private readonly IActivityLogger _activityLogger;
    private readonly INotificationPublisher _notifications;
    private readonly TaskDetailsBuilder _builder;

    public TaskWorkflowService(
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

    public async Task<Result<TaskDetailsDto>> StartAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;
        if (!await Uow.TaskAssignees.IsAssignedAsync(taskId, tc.Project.UserId, cancellationToken))
            return ProjectTaskErrors.NotAssignee;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(tc.Task, rowVersion);

        // Finish-to-Start: a task cannot start before all its predecessors are completed.
        if (tc.Task.Status == ProjectTaskStatus.Assigned
            && await Uow.TaskDependencies.HasIncompletePredecessorsAsync(tc.Task.ProjectId, taskId, cancellationToken))
            return ProjectTaskErrors.DependenciesNotFinished;

        var now = UtcNow;
        var oldStatus = tc.Task.Status;

        var started = tc.Task.Start(now);
        if (started.IsFailure) return started.Error;

        // If another assignee already started the task, nothing changed and nothing is recorded.
        if (tc.Task.Status != oldStatus)
        {
            await Uow.TaskStatusHistory.AddAsync(
                TaskStatusHistory.Create(taskId, tc.Project.UserId, oldStatus, tc.Task.Status, null, now), cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);
        }

        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> SubmitForReviewAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;
        if (!await Uow.TaskAssignees.IsAssignedAsync(taskId, tc.Project.UserId, cancellationToken))
            return ProjectTaskErrors.NotAssignee;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(tc.Task, rowVersion);

        var now = UtcNow;
        var oldStatus = tc.Task.Status;

        // An overdue task can still be submitted: overdue is an indicator, not a status.
        var submitted = tc.Task.SubmitForReview(now);
        if (submitted.IsFailure) return submitted.Error;

        await Uow.TaskStatusHistory.AddAsync(
            TaskStatusHistory.Create(taskId, tc.Project.UserId, oldStatus, tc.Task.Status, null, now), cancellationToken);

        var teamLeaders = await Uow.ProjectMembers.GetActiveUserIdsByRoleAsync(
            tc.Task.ProjectId, ProjectRole.TeamLeader, cancellationToken);

        await _notifications.PublishAsync(
            teamLeaders,
            NotificationType.TaskSubmittedForReview,
            "Task awaiting review",
            $"\"{tc.Task.Title}\" in \"{tc.Project.Name}\" was submitted for review.",
            tc.Task.ProjectId, taskId, tc.Project.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }

    public Task<Result<TaskDetailsDto>> ApproveAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default)
        => ReviewAsync(taskId, ReviewDecision.Approved, null, request.RowVersion, cancellationToken);

    public Task<Result<TaskDetailsDto>> RejectAsync(int taskId, RejectTaskRequest request, CancellationToken cancellationToken = default)
        => ReviewAsync(taskId, ReviewDecision.Rejected, request.Reason, request.RowVersion, cancellationToken);

    public async Task<Result<AssignmentRejectionDto>> RejectAssignmentAsync(
        int taskId, RejectAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;
        if (!await Uow.TaskAssignees.IsAssignedAsync(taskId, tc.Project.UserId, cancellationToken))
            return ProjectTaskErrors.NotAssignee;

        var guard = tc.Task.EnsureModifiable();
        if (guard.IsFailure) return guard.Error;
        if (tc.Task.Status == ProjectTaskStatus.UnderReview) return CannotRejectNow;

        if (await Uow.AssignmentRejections.HasPendingAsync(taskId, tc.Project.UserId, cancellationToken))
            return ProjectTaskErrors.RejectionAlreadyPending;

        var created = TaskAssignmentRejection.Create(tc.Task.ProjectId, taskId, tc.Project.UserId, request.Reason, UtcNow);
        if (created.IsFailure) return created.Error;
        var rejection = created.Value;

        await Uow.AssignmentRejections.AddAsync(rejection, cancellationToken);

        await _activityLogger.LogAsync(ActivityAction.AssignmentRejected, tc.Task.ProjectId, taskId,
            new { tc.Task.Title }, request.Reason, cancellationToken: cancellationToken);

        // The rejection is sent to the Team Leaders of the project.
        var teamLeaders = await Uow.ProjectMembers.GetActiveUserIdsByRoleAsync(
            tc.Task.ProjectId, ProjectRole.TeamLeader, cancellationToken);

        await _notifications.PublishAsync(
            teamLeaders,
            NotificationType.AssignmentRejected,
            "Task assignment rejected",
            $"An employee rejected \"{tc.Task.Title}\" in \"{tc.Project.Name}\".",
            tc.Task.ProjectId, taskId, tc.Project.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);

        var names = await GetUserNamesAsync(new[] { tc.Project.UserId }, cancellationToken);
        return rejection.ToDto(tc.Task.Title, NameOf(names, tc.Project.UserId));
    }

    public async Task<Result<PagedResult<AssignmentRejectionDto>>> ListPendingRejectionsAsync(
        int projectId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var context = await Access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;
        if (!context.Value.CanManageTasks) return ProjectMemberErrors.InsufficientRole;

        var page = await Uow.AssignmentRejections.GetPendingByProjectAsync(
            projectId, pagination.PageNumber, pagination.PageSize, cancellationToken);

        var items = await MapRejectionsAsync(page.Items, cancellationToken);
        return new PagedResult<AssignmentRejectionDto>(items, pagination.PageNumber, pagination.PageSize, page.TotalCount);
    }

    public async Task<Result<AssignmentRejectionDto>> HandleRejectionAsync(
        int rejectionId, HandleRejectionRequest request, CancellationToken cancellationToken = default)
    {
        var rejection = await Uow.AssignmentRejections.GetByIdAsync(rejectionId, cancellationToken);
        if (rejection is null) return ProjectTaskErrors.RejectionNotFound;

        var context = await Access.GetContextAsync(rejection.ProjectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        // Handling an employee's rejection is a Team Leader responsibility (Admin can step in).
        var ctx = context.Value;
        if (!(ctx.IsTeamLeader || ctx.IsAdmin)) return ProjectMemberErrors.InsufficientRole;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(rejection, rowVersion);

        var task = await Uow.Tasks.GetByIdAsync(rejection.TaskId, cancellationToken);
        var now = UtcNow;

        if (request.UnassignEmployee && task is not null)
        {
            var guard = task.EnsureModifiable();
            if (guard.IsFailure) return guard.Error;

            var assignees = await Uow.TaskAssignees.GetByTaskAsync(task.Id, cancellationToken);
            var toRemove = assignees.Where(a => a.UserId == rejection.UserId).ToList();

            // The task must keep at least one assignee: reassign it first when the employee is the only one.
            if (assignees.Count - toRemove.Count < 1) return ProjectTaskErrors.NoAssignees;

            Uow.TaskAssignees.RemoveRange(toRemove);
            task.MarkUpdated(now);

            await _notifications.PublishAsync(
                new[] { rejection.UserId },
                NotificationType.AssigneesChanged,
                "Task reassigned",
                $"You were removed from \"{task.Title}\" after your rejection.",
                rejection.ProjectId, task.Id, ctx.UserId, cancellationToken);
        }

        var handled = rejection.MarkHandled(ctx.UserId, now);
        if (handled.IsFailure) return handled.Error;

        await _activityLogger.LogAsync(ActivityAction.AssignmentRejectionHandled, rejection.ProjectId, rejection.TaskId,
            new { rejectionId = rejection.Id, unassigned = request.UnassignEmployee }, cancellationToken: cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);

        var mapped = await MapRejectionsAsync(new[] { rejection }, cancellationToken);
        return mapped[0];
    }

    private async Task<Result<TaskDetailsDto>> ReviewAsync(
        int taskId, ReviewDecision decision, string? reason, uint? rowVersion, CancellationToken cancellationToken)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;

        // Task review is exclusively a Team Leader responsibility (not the Project Manager, not even Admin).
        // If the project has no Team Leader, nobody can review until one is assigned.
        if (!tc.Project.IsTeamLeader) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        if (rowVersion is { } version) Uow.SetExpectedRowVersion(tc.Task, version);

        var now = UtcNow;
        var oldStatus = tc.Task.Status;

        var review = TaskReview.Create(tc.Task.ProjectId, taskId, tc.Project.UserId, decision, reason, now);
        if (review.IsFailure) return review.Error;

        // Approve: UnderReview -> Completed in the same transaction. Reject: UnderReview -> InProgress.
        var transition = decision == ReviewDecision.Approved ? tc.Task.Approve(now) : tc.Task.Reject(now);
        if (transition.IsFailure) return transition.Error;

        await Uow.TaskReviews.AddAsync(review.Value, cancellationToken);
        await Uow.TaskStatusHistory.AddAsync(
            TaskStatusHistory.Create(taskId, tc.Project.UserId, oldStatus, tc.Task.Status, reason, now), cancellationToken);

        var approved = decision == ReviewDecision.Approved;
        await _activityLogger.LogAsync(
            approved ? ActivityAction.TaskApproved : ActivityAction.TaskRejected,
            tc.Task.ProjectId, taskId, new { tc.Task.Title }, reason, cancellationToken: cancellationToken);

        var recipients = (await Uow.TaskAssignees.GetByTaskAsync(taskId, cancellationToken))
            .Select(a => a.UserId)
            .Append(tc.Task.CreatedBy)
            .ToList();

        await _notifications.PublishAsync(
            recipients,
            approved ? NotificationType.TaskApproved : NotificationType.TaskRejected,
            approved ? "Task approved" : "Task rejected",
            approved
                ? $"\"{tc.Task.Title}\" in \"{tc.Project.Name}\" was approved and completed."
                : $"\"{tc.Task.Title}\" in \"{tc.Project.Name}\" was rejected: {reason}",
            tc.Task.ProjectId, taskId, tc.Project.UserId, cancellationToken);

        // Two Team Leaders reviewing at the same time: the second save fails with a concurrency conflict.
        await Uow.SaveChangesAsync(cancellationToken);
        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }

    private async Task<IReadOnlyList<AssignmentRejectionDto>> MapRejectionsAsync(
        IReadOnlyCollection<TaskAssignmentRejection> rejections, CancellationToken cancellationToken)
    {
        var taskIds = rejections.Select(r => r.TaskId).Distinct().ToList();
        var titles = taskIds.Count == 0
            ? new Dictionary<int, string>()
            : (await Uow.Tasks.FindAsync(t => taskIds.Contains(t.Id), cancellationToken)).ToDictionary(t => t.Id, t => t.Title);

        var names = await GetUserNamesAsync(rejections.Select(r => r.UserId), cancellationToken);

        return rejections
            .Select(r => r.ToDto(titles.TryGetValue(r.TaskId, out var title) ? title : "(deleted task)", NameOf(names, r.UserId)))
            .ToList();
    }
}
