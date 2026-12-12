using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IReportService
{
    Task<Result<IReadOnlyList<ProjectProgressDto>>> ProjectProgressAsync(ReportQuery query, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<StatusCountDto>>> TaskStatusAsync(ReportQuery query, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<TaskListItemDto>>> OverdueTasksAsync(OverdueReportQuery query, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<EmployeePerformanceDto>>> EmployeeCompletionAsync(ReportQuery query, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PriorityCountDto>>> TaskPriorityAsync(ReportQuery query, CancellationToken cancellationToken = default);
}
