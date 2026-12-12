using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Activity;
using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

/// <summary>
/// Dashboards are always computed from the database (no caching): the data changes with every
/// task operation, and the queries are simple aggregates on indexed columns.
/// </summary>
public sealed class DashboardService : ServiceBase, IDashboardService
{
    private readonly IProjectAccessService _access;
    private readonly IActivityLogService _activityLogService;

    public DashboardService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IActivityLogService activityLogService)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
        _activityLogService = activityLogService;
    }

    public async Task<Result<AdminDashboardDto>> GetAdminAsync(CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var now = UtcNow;

        var totalProjects = await Uow.Projects.CountAsync(null, cancellationToken);
        var activeProjects = await Uow.Projects.CountAsync(p => p.Status == ProjectStatus.Active, cancellationToken);
        var archivedProjects = await Uow.Projects.CountAsync(p => p.Status == ProjectStatus.Archived, cancellationToken);
        var completedProjects = await Uow.Projects.CountAsync(p => p.Status == ProjectStatus.Completed, cancellationToken);
        var totalUsers = await Uow.Users.CountAsync(null, cancellationToken);
        var activeUsers = await Uow.Users.CountAsync(u => u.IsActive, cancellationToken);

        var statusCounts = await Uow.Tasks.GetStatusCountsAsync(null, null, cancellationToken);
        var overdue = await Uow.Tasks.CountOverdueAsync(null, null, now, cancellationToken);
        var progress = await Uow.Tasks.GetProjectsProgressAsync(null, now, cancellationToken);

        var recent = await _activityLogService.SearchAsync(new ActivityLogQuery { PageNumber = 1, PageSize = 10 }, cancellationToken);
        if (recent.IsFailure) return recent.Error;

        return new AdminDashboardDto(
            totalProjects, activeProjects, archivedProjects, completedProjects,
            totalUsers, activeUsers, overdue,
            statusCounts.Select(s => s.ToDto()).ToList(),
            progress.Select(p => p.ToDto()).ToList(),
            recent.Value.Items);
    }

    public async Task<Result<ProjectDashboardDto>> GetProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        // Project Manager, Team Leader and Admin. Employees have their own dashboard.
        if (!context.Value.CanViewProjectReports) return ProjectMemberErrors.InsufficientRole;

        var now = UtcNow;
        var ctx = context.Value;

        var progress = (await Uow.Tasks.GetProjectsProgressAsync(new[] { projectId }, now, cancellationToken)).FirstOrDefault();
        var statusCounts = await Uow.Tasks.GetStatusCountsAsync(projectId, null, cancellationToken);
        var priorityCounts = await Uow.Tasks.GetPriorityCountsAsync(projectId, null, cancellationToken);
        var overdue = await Uow.Tasks.CountOverdueAsync(projectId, null, now, cancellationToken);
        var team = await Uow.Tasks.GetEmployeeCompletionAsync(projectId, null, null, cancellationToken);

        var awaitingReview = await Uow.Tasks.GetPagedListAsync(
            new ProjectTaskFilter(ProjectId: projectId, Status: ProjectTaskStatus.UnderReview), 1, 10, now, cancellationToken);

        var approved = await Uow.TaskReviews.CountAsync(
            r => r.ProjectId == projectId && r.Decision == ReviewDecision.Approved, cancellationToken);
        var rejected = await Uow.TaskReviews.CountAsync(
            r => r.ProjectId == projectId && r.Decision == ReviewDecision.Rejected, cancellationToken);

        var progressDto = progress?.ToDto()
            ?? new ProjectProgressDto(projectId, ctx.Name, 0, 0, 0, 0, 0);

        return new ProjectDashboardDto(
            projectId,
            ctx.Name,
            ctx.Status,
            progressDto,
            statusCounts.Select(s => s.ToDto()).ToList(),
            priorityCounts.Select(p => p.ToDto()).ToList(),
            overdue,
            team.Select(t => t.ToDto()).ToList(),
            awaitingReview.Items.Select(t => t.ToDto()).ToList(),
            approved,
            rejected);
    }

    public async Task<Result<EmployeeDashboardDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId.IsFailure) return userId.Error;

        var now = UtcNow;

        var statusCounts = await Uow.Tasks.GetStatusCountsAsync(null, userId.Value, cancellationToken);
        var priorityCounts = await Uow.Tasks.GetPriorityCountsAsync(null, userId.Value, cancellationToken);
        var overdue = await Uow.Tasks.CountOverdueAsync(null, userId.Value, now, cancellationToken);

        // The repository lists open tasks first, ordered by due date.
        var upcoming = await Uow.Tasks.GetPagedListAsync(
            new ProjectTaskFilter(AssigneeUserId: userId.Value), 1, 10, now, cancellationToken);

        var unread = await Uow.Notifications.CountUnreadAsync(userId.Value, cancellationToken);

        return new EmployeeDashboardDto(
            statusCounts.Select(s => s.ToDto()).ToList(),
            priorityCounts.Select(p => p.ToDto()).ToList(),
            overdue,
            upcoming.Items.Select(t => t.ToDto()).ToList(),
            unread);
    }
}
