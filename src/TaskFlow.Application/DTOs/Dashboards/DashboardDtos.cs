using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Activity;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Dashboards;

public sealed record StatusCountDto(ProjectTaskStatus Status, int Count);

public sealed record PriorityCountDto(TaskPriority Priority, int Count);

public sealed record ProjectProgressDto(
    int ProjectId,
    string ProjectName,
    int TotalTasks,
    int CompletedTasks,
    int CancelledTasks,
    int OverdueTasks,
    double ProgressPercent);

public sealed record EmployeePerformanceDto(int UserId, string FullName, int CompletedTasks, int OpenTasks);

public sealed record AdminDashboardDto(
    int TotalProjects,
    int ActiveProjects,
    int ArchivedProjects,
    int CompletedProjects,
    int TotalUsers,
    int ActiveUsers,
    int OverdueTasks,
    IReadOnlyList<StatusCountDto> TaskStatusCounts,
    IReadOnlyList<ProjectProgressDto> ProjectProgress,
    IReadOnlyList<ActivityLogDto> RecentActivity);

public sealed record ProjectDashboardDto(
    int ProjectId,
    string ProjectName,
    ProjectStatus ProjectStatus,
    ProjectProgressDto Progress,
    IReadOnlyList<StatusCountDto> StatusCounts,
    IReadOnlyList<PriorityCountDto> PriorityCounts,
    int OverdueTasks,
    IReadOnlyList<EmployeePerformanceDto> TeamPerformance,
    IReadOnlyList<TaskListItemDto> AwaitingReview,
    int ApprovedReviews,
    int RejectedReviews);

public sealed record EmployeeDashboardDto(
    IReadOnlyList<StatusCountDto> StatusCounts,
    IReadOnlyList<PriorityCountDto> PriorityCounts,
    int OverdueTasks,
    IReadOnlyList<TaskListItemDto> UpcomingTasks,
    int UnreadNotifications);

public class ReportQuery
{
    /// <summary>Required for non-admin users. Admin may omit it to get system-wide data.</summary>
    public int? ProjectId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class OverdueReportQuery : PaginationParams
{
    public int? ProjectId { get; set; }
}
