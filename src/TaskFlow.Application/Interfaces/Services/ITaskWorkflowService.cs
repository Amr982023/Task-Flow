using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskWorkflowService
{
    Task<Result<TaskDetailsDto>> StartAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> SubmitForReviewAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> ApproveAsync(int taskId, TaskActionRequest request, CancellationToken cancellationToken = default);
    Task<Result<TaskDetailsDto>> RejectAsync(int taskId, RejectTaskRequest request, CancellationToken cancellationToken = default);

    Task<Result<AssignmentRejectionDto>> RejectAssignmentAsync(int taskId, RejectAssignmentRequest request, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<AssignmentRejectionDto>>> ListPendingRejectionsAsync(int projectId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<Result<AssignmentRejectionDto>> HandleRejectionAsync(int rejectionId, HandleRejectionRequest request, CancellationToken cancellationToken = default);
}
