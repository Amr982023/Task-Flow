using TaskFlow.Application.Common;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

/// <summary>A task together with its project and what the current user may do in it.</summary>
public sealed record TaskContext(ProjectTask Task, ProjectContext Project);

/// <summary>Shared loading + visibility rules for every service that works on one task.</summary>
public abstract class TaskServiceBase : ServiceBase
{
    protected TaskServiceBase(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access)
        : base(uow, currentUser, timeProvider)
    {
        Access = access;
    }

    protected IProjectAccessService Access { get; }

    /// <summary>Loads the task and checks the user belongs to its project (Admin always does).</summary>
    protected async Task<Result<TaskContext>> LoadTaskAsync(int taskId, CancellationToken cancellationToken)
    {
        var task = await Uow.Tasks.GetByIdAsync(taskId, cancellationToken);
        if (task is null) return ProjectTaskErrors.NotFound;

        var context = await Access.GetContextAsync(task.ProjectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        return new TaskContext(task, context.Value);
    }

    /// <summary>Same as <see cref="LoadTaskAsync"/>, and an Employee only sees the tasks assigned to him.</summary>
    protected async Task<Result<TaskContext>> LoadVisibleTaskAsync(int taskId, CancellationToken cancellationToken)
    {
        var loaded = await LoadTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded;

        var context = loaded.Value;
        if (context.Project.IsEmployee
            && !await Uow.TaskAssignees.IsAssignedAsync(taskId, context.Project.UserId, cancellationToken))
            return ProjectTaskErrors.NotAssignee;

        return context;
    }

    protected async Task<Dictionary<int, string>> GetUserNamesAsync(IEnumerable<int> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, string>();

        var users = await Uow.Users.GetByIdsAsync(ids, cancellationToken);
        return users.ToDictionary(u => u.Id, u => u.FullName);
    }

    protected static string NameOf(Dictionary<int, string> names, int userId)
        => names.TryGetValue(userId, out var name) ? name : "Unknown";
}
