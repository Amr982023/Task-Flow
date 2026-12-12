using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<Result<AdminDashboardDto>> GetAdminAsync(CancellationToken cancellationToken = default);
    Task<Result<ProjectDashboardDto>> GetProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<Result<EmployeeDashboardDto>> GetMineAsync(CancellationToken cancellationToken = default);
}
