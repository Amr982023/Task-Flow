using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Projects;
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

public sealed class ProjectService : ServiceBase, IProjectService
{
    private static readonly Error OpenTasksRemain = Error.Conflict(
        "Project.OpenTasksRemain",
        "The project still has unfinished tasks. Finish them or complete the project with the option to cancel open tasks.");

    private readonly IProjectAccessService _access;
    private readonly IActivityLogger _activityLogger;
    private readonly INotificationPublisher _notifications;

    public ProjectService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IActivityLogger activityLogger,
        INotificationPublisher notifications)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
        _activityLogger = activityLogger;
        _notifications = notifications;
    }

    public async Task<Result<PagedResult<ProjectListItemDto>>> ListAsync(ProjectQuery query, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        // Admin sees every project; everybody else only the projects where he is an active member.
        int? memberUserId = CurrentUser.IsAdmin ? null : userId.Value;

        var page = await Uow.Projects.GetPagedListAsync(
            new ProjectFilter(query.Search, query.Status), memberUserId, query.PageNumber, query.PageSize, cancellationToken);

        return new PagedResult<ProjectListItemDto>(
            page.Items.Select(p => p.ToDto()).ToList(), query.PageNumber, query.PageSize, page.TotalCount);
    }

    public async Task<Result<ProjectDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var project = await Uow.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        return await BuildDtoAsync(project, cancellationToken);
    }

    public async Task<Result<ProjectDto>> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        User? manager = null;
        if (request.ProjectManagerId is { } managerId)
        {
            manager = await Uow.Users.GetByIdAsync(managerId, cancellationToken);
            if (manager is null) return UserErrors.NotFound;
            if (!manager.IsActive) return UserErrors.Inactive;
        }

        var created = Project.Create(request.Name, request.Description, request.StartDate, request.EndDate, UtcNow);
        if (created.IsFailure) return created.Error;
        var project = created.Value;

        var result = await Uow.ExecuteInTransactionAsync<Result<ProjectDto>>(async () =>
        {
            await Uow.Projects.AddAsync(project, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken); // the new Id is needed for the member row and the logs

            await _activityLogger.LogAsync(ActivityAction.ProjectCreated, project.Id, null,
                new { project.Name }, cancellationToken: cancellationToken);

            if (manager is not null)
            {
                await Uow.ProjectMembers.AddAsync(
                    ProjectMember.Create(project.Id, manager.Id, ProjectRole.ProjectManager, UtcNow), cancellationToken);

                await _activityLogger.LogAsync(ActivityAction.ProjectManagerChanged, project.Id, null,
                    new { previousManagerId = (int?)null, newManagerId = manager.Id }, cancellationToken: cancellationToken);

                await _notifications.PublishAsync(
                    new[] { manager.Id },
                    NotificationType.ProjectRoleChanged,
                    "You are the Project Manager",
                    $"You were assigned as Project Manager of \"{project.Name}\".",
                    project.Id, null, CurrentUser.UserId, cancellationToken);
            }

            await Uow.SaveChangesAsync(cancellationToken);
            return project.ToDto(null, manager is not null);
        }, cancellationToken);

        if (result.IsSuccess && manager is not null)
            await _access.InvalidateAsync(project.Id, manager.Id, cancellationToken);

        return result;
    }

    public async Task<Result<ProjectDto>> UpdateAsync(int id, UpdateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var project = await Uow.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(project, rowVersion);

        var updated = project.UpdateInfo(request.Name, request.Description, request.StartDate, request.EndDate);
        if (updated.IsFailure) return updated.Error;

        await _activityLogger.LogAsync(ActivityAction.ProjectUpdated, project.Id, null,
            new { project.Name, project.StartDate, project.EndDate }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(project.Id, cancellationToken: cancellationToken);

        return await BuildDtoAsync(project, cancellationToken);
    }

    public Task<Result<ProjectDto>> ArchiveAsync(int id, ProjectActionRequest request, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, request.RowVersion, p => p.Archive(), ActivityAction.ProjectArchived, cancellationToken);

    public Task<Result<ProjectDto>> ReactivateAsync(int id, ProjectActionRequest request, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, request.RowVersion, p => p.Reactivate(), ActivityAction.ProjectReactivated, cancellationToken);

    public async Task<Result<ProjectDto>> CompleteAsync(int id, CompleteProjectRequest request, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(id, cancellationToken);
        if (context.IsFailure) return context.Error;

        // Project completion is an explicit decision of the Project Manager or the Admin.
        var ctx = context.Value;
        if (!(ctx.IsAdmin || ctx.IsProjectManager)) return ProjectMemberErrors.InsufficientRole;

        var project = await Uow.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(project, rowVersion);

        var openTasks = await Uow.Tasks.FindAsync(
            t => t.ProjectId == id
                 && t.Status != ProjectTaskStatus.Completed
                 && t.Status != ProjectTaskStatus.Cancelled,
            cancellationToken);

        if (openTasks.Count > 0 && !request.CancelOpenTasks) return OpenTasksRemain;

        var completed = project.Complete();
        if (completed.IsFailure) return completed.Error;

        var now = UtcNow;
        const string reason = "The project was completed.";
        foreach (var task in openTasks)
        {
            var oldStatus = task.Status;
            var cancelled = task.Cancel(reason, now);
            if (cancelled.IsFailure) return cancelled.Error;

            await Uow.TaskStatusHistory.AddAsync(
                TaskStatusHistory.Create(task.Id, ctx.UserId, oldStatus, ProjectTaskStatus.Cancelled, reason, now),
                cancellationToken);
        }

        await _activityLogger.LogAsync(ActivityAction.ProjectCompleted, id, null,
            new { cancelledTasks = openTasks.Count }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(id, cancellationToken: cancellationToken);

        return await BuildDtoAsync(project, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin;

        var project = await Uow.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return Result.Failure(ProjectErrors.NotFound);

        // Permanent deletion only for a project that never had members or tasks; otherwise it must be archived.
        if (await Uow.ProjectMembers.AnyForProjectAsync(id, cancellationToken)
            || await Uow.Tasks.AnyForProjectAsync(id, cancellationToken))
            return Result.Failure(ProjectErrors.HasMembersOrTasks);

        // The log keeps the project id in its details: the project row itself is about to disappear.
        await _activityLogger.LogAsync(ActivityAction.ProjectDeleted, null, null,
            new { projectId = project.Id, project.Name }, cancellationToken: cancellationToken);

        Uow.Projects.Remove(project);
        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(id, cancellationToken: cancellationToken);

        return Result.Success();
    }

    private async Task<Result<ProjectDto>> ChangeStatusAsync(
        int id,
        uint? rowVersion,
        Func<Project, Result> change,
        ActivityAction action,
        CancellationToken cancellationToken)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var project = await Uow.Projects.GetByIdAsync(id, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        if (rowVersion is { } version) Uow.SetExpectedRowVersion(project, version);

        var changed = change(project);
        if (changed.IsFailure) return changed.Error;

        await _activityLogger.LogAsync(action, project.Id, null, new { project.Name }, cancellationToken: cancellationToken);
        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(project.Id, cancellationToken: cancellationToken);

        return await BuildDtoAsync(project, cancellationToken);
    }

    private async Task<Result<ProjectDto>> BuildDtoAsync(Project project, CancellationToken cancellationToken)
    {
        var context = await _access.GetContextAsync(project.Id, cancellationToken);
        if (context.IsFailure) return context.Error;

        return project.ToDto(context.Value.Role, context.Value.HasManager);
    }
}
