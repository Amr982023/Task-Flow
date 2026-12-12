using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

/// <summary>
/// Reports respect roles: Admin may ask for the whole system (no project) or one project;
/// Project Manager and Team Leader only for their own project. Employees have no reports.
/// </summary>
public sealed class ReportService : ServiceBase, IReportService
{
    private readonly IProjectAccessService _access;

    public ReportService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
    }

    public async Task<Result<IReadOnlyList<ProjectProgressDto>>> ProjectProgressAsync(ReportQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(query.ProjectId, cancellationToken);
        if (scope.IsFailure) return scope.Error;

        IReadOnlyCollection<int>? ids = scope.Value is { } projectId ? new[] { projectId } : null;
        var progress = await Uow.Tasks.GetProjectsProgressAsync(ids, UtcNow, cancellationToken);
        return progress.Select(p => p.ToDto()).ToList();
    }

    public async Task<Result<IReadOnlyList<StatusCountDto>>> TaskStatusAsync(ReportQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(query.ProjectId, cancellationToken);
        if (scope.IsFailure) return scope.Error;

        var counts = await Uow.Tasks.GetStatusCountsAsync(scope.Value, null, cancellationToken);
        return counts.Select(c => c.ToDto()).ToList();
    }

    public async Task<Result<PagedResult<TaskListItemDto>>> OverdueTasksAsync(OverdueReportQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(query.ProjectId, cancellationToken);
        if (scope.IsFailure) return scope.Error;

        var page = await Uow.Tasks.GetPagedListAsync(
            new ProjectTaskFilter(ProjectId: scope.Value, Overdue: true), query.PageNumber, query.PageSize, UtcNow, cancellationToken);

        return new PagedResult<TaskListItemDto>(
            page.Items.Select(t => t.ToDto()).ToList(), query.PageNumber, query.PageSize, page.TotalCount);
    }

    public async Task<Result<IReadOnlyList<EmployeePerformanceDto>>> EmployeeCompletionAsync(ReportQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(query.ProjectId, cancellationToken);
        if (scope.IsFailure) return scope.Error;

        var rows = await Uow.Tasks.GetEmployeeCompletionAsync(scope.Value, query.From.ToUtc(), query.To.ToUtc(), cancellationToken);
        return rows.Select(r => r.ToDto()).ToList();
    }

    public async Task<Result<IReadOnlyList<PriorityCountDto>>> TaskPriorityAsync(ReportQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(query.ProjectId, cancellationToken);
        if (scope.IsFailure) return scope.Error;

        var counts = await Uow.Tasks.GetPriorityCountsAsync(scope.Value, null, cancellationToken);
        return counts.Select(c => c.ToDto()).ToList();
    }

    /// <summary>Returns the project to report on, or null meaning "the whole system" (Admin only).</summary>
    private async Task<Result<int?>> ResolveScopeAsync(int? projectId, CancellationToken cancellationToken)
    {
        if (projectId is null)
        {
            var admin = RequireAdmin();
            if (admin.IsFailure) return admin.Error;
            return (int?)null;
        }

        var context = await _access.GetContextAsync(projectId.Value, cancellationToken);
        if (context.IsFailure) return context.Error;
        if (!context.Value.CanViewProjectReports) return ProjectMemberErrors.InsufficientRole;

        return (int?)projectId.Value;
    }
}
