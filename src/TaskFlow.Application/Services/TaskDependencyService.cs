using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class TaskDependencyService : TaskServiceBase, ITaskDependencyService
{
    private static readonly Error TooLate = Error.Conflict(
        "Task.DependencyTooLate", "Dependencies can only be changed before the task starts.");

    private static readonly Error OtherProject = Error.Validation(
        "Task.DependencyOtherProject", "A task can only depend on a task of the same project.");

    private readonly TaskDetailsBuilder _builder;

    public TaskDependencyService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        TaskDetailsBuilder builder)
        : base(uow, currentUser, timeProvider, access)
    {
        _builder = builder;
    }

    public async Task<Result<TaskDetailsDto>> AddAsync(int taskId, AddDependencyRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.CanManageTasks) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        var guard = tc.Task.EnsureModifiable();
        if (guard.IsFailure) return guard.Error;
        if (tc.Task.Status is not (ProjectTaskStatus.Created or ProjectTaskStatus.Assigned)) return TooLate;

        var predecessor = await Uow.Tasks.GetByIdAsync(request.PredecessorTaskId, cancellationToken);
        if (predecessor is null) return ProjectTaskErrors.NotFound;
        if (predecessor.ProjectId != tc.Task.ProjectId) return OtherProject;

        var created = TaskDependency.Create(tc.Task.ProjectId, predecessor.Id, tc.Task.Id);
        if (created.IsFailure) return created.Error;

        if (await Uow.TaskDependencies.GetAsync(tc.Task.ProjectId, predecessor.Id, tc.Task.Id, cancellationToken) is not null)
            return ProjectTaskErrors.DependencyAlreadyExists;

        return await Uow.ExecuteInTransactionAsync<Result<TaskDetailsDto>>(async () =>
        {
            // The cycle check and the insert run in one transaction (the repository also takes a lock
            // per project), so two concurrent requests cannot create a cycle together.
            if (await Uow.TaskDependencies.WouldCreateCycleAsync(tc.Task.ProjectId, predecessor.Id, tc.Task.Id, cancellationToken))
                return ProjectTaskErrors.DependencyCycle;

            await Uow.TaskDependencies.AddAsync(created.Value, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);

            return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
        }, cancellationToken);
    }

    public async Task<Result<TaskDetailsDto>> RemoveAsync(int taskId, int predecessorTaskId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;
        if (!tc.Project.CanManageTasks) return ProjectMemberErrors.InsufficientRole;
        if (!tc.Project.IsActive) return ProjectErrors.NotActive;

        var dependency = await Uow.TaskDependencies.GetAsync(tc.Task.ProjectId, predecessorTaskId, taskId, cancellationToken);
        if (dependency is null) return ProjectTaskErrors.DependencyNotFound;

        Uow.TaskDependencies.Remove(dependency);
        await Uow.SaveChangesAsync(cancellationToken);

        return await _builder.BuildAsync(tc.Task, tc.Project.Name, cancellationToken);
    }
}
