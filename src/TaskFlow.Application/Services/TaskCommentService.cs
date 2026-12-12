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

public sealed class TaskCommentService : TaskServiceBase, ITaskCommentService
{
    private readonly INotificationPublisher _notifications;

    public TaskCommentService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        INotificationPublisher notifications)
        : base(uow, currentUser, timeProvider, access)
    {
        _notifications = notifications;
    }

    public async Task<Result<PagedResult<CommentDto>>> ListAsync(
        int taskId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var page = await Uow.TaskComments.GetPagedByTaskAsync(taskId, pagination.PageNumber, pagination.PageSize, cancellationToken);
        return new PagedResult<CommentDto>(
            page.Items.Select(c => c.ToDto()).ToList(), pagination.PageNumber, pagination.PageSize, page.TotalCount);
    }

    public async Task<Result<CommentDto>> AddAsync(int taskId, CreateCommentRequest request, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTaskAsync(taskId, cancellationToken);
        if (loaded.IsFailure) return loaded.Error;

        var tc = loaded.Value;

        // Comments are written by project members (an Admin who is not a member can read and delete, not write).
        if (await Access.GetMemberRoleAsync(tc.Task.ProjectId, tc.Project.UserId, cancellationToken) is null)
            return ProjectMemberErrors.NotAMember;

        var created = TaskComment.Create(tc.Task.ProjectId, taskId, tc.Project.UserId, request.Content, UtcNow);
        if (created.IsFailure) return created.Error;

        await Uow.TaskComments.AddAsync(created.Value, cancellationToken);

        var recipients = (await Uow.TaskAssignees.GetByTaskAsync(taskId, cancellationToken))
            .Select(a => a.UserId)
            .Append(tc.Task.CreatedBy);

        await _notifications.PublishAsync(
            recipients,
            NotificationType.TaskCommented,
            "New comment",
            $"New comment on \"{tc.Task.Title}\" in \"{tc.Project.Name}\".",
            tc.Task.ProjectId, taskId, tc.Project.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);

        var names = await GetUserNamesAsync(new[] { tc.Project.UserId }, cancellationToken);
        var comment = created.Value;
        return new CommentDto(comment.Id, taskId, comment.UserId, NameOf(names, comment.UserId), comment.Content, comment.CreatedAt);
    }

    public async Task<Result> DeleteAsync(int commentId, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return Result.Failure(userId.Error);

        var comment = await Uow.TaskComments.GetByIdAsync(commentId, cancellationToken);
        if (comment is null) return Result.Failure(ProjectTaskErrors.CommentNotFound);

        // A user deletes his own comment; Admin deletes any. Project Manager and Team Leader cannot delete others'.
        if (comment.UserId != userId.Value && !CurrentUser.IsAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        Uow.TaskComments.Remove(comment);
        await Uow.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
