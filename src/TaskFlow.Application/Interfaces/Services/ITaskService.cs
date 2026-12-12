using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskService
{
    Task<Result<TaskDetailsDto>> CreateAsync(int projectId, CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> GetAsync(int taskId, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<TaskListItemDto>>> ListByProjectAsync(int projectId, TaskQuery query, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<TaskListItemDto>>> ListMineAsync(TaskQuery query, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> UpdateAsync(int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> ChangeAssigneesAsync(int taskId, ChangeAssigneesRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> CancelAsync(int taskId, ReasonRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int taskId, ReasonRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskHistoryDto>> GetHistoryAsync(int taskId, CancellationToken cancellationToken = default);
}
