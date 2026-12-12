using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskDependencyService
{
    Task<Result<TaskDetailsDto>> AddAsync(int taskId, AddDependencyRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> RemoveAsync(int taskId, int predecessorTaskId, CancellationToken cancellationToken = default);
}
