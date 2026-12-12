using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Activity;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class ActivityLogService : ServiceBase, IActivityLogService
{
    private readonly IProjectAccessService _access;

    public ActivityLogService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
    }

    public async Task<Result<PagedResult<ActivityLogDto>>> SearchAsync(ActivityLogQuery query, CancellationToken cancellationToken = default)
    {
        if (query.ProjectId is { } projectId)
        {
            // Project activity: Admin, Project Manager and Team Leader of that project.
            var context = await _access.GetContextAsync(projectId, cancellationToken);
            if (context.IsFailure) return context.Error;
            if (!context.Value.CanViewProjectReports) return ProjectMemberErrors.InsufficientRole;
        }
        else
        {
            // System-wide activity is for Admin only.
            var admin = RequireAdmin();
            if (admin.IsFailure) return admin.Error;
        }

        var page = await Uow.ActivityLogs.SearchAsync(
            new ActivityLogFilter(query.ProjectId, query.TaskId, query.ActorUserId, query.Action, query.From.ToUtc(), query.To.ToUtc()),
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var users = await Uow.Users.GetByIdsAsync(page.Items.Select(l => l.ActorUserId).Distinct().ToList(), cancellationToken);
        var names = users.ToDictionary(u => u.Id, u => u.FullName);

        var items = page.Items
            .Select(l => new ActivityLogDto(
                l.Id, l.ActorUserId, names.TryGetValue(l.ActorUserId, out var name) ? name : "Unknown",
                l.ProjectId, l.TaskId, l.Action, l.Details, l.Reason, l.CreatedAt))
            .ToList();

        return new PagedResult<ActivityLogDto>(items, query.PageNumber, query.PageSize, page.TotalCount);
    }
}
