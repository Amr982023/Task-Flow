using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IProjectExtensionService
{
    Task<Result<ExtensionRequestDto>> CreateAsync(int projectId, CreateExtensionRequest request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ExtensionRequestDto>>> ListByProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<ExtensionRequestDto>>> ListPendingAsync(PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<Result<ExtensionRequestDto>> ApproveAsync(int requestId, DecideExtensionRequest request, CancellationToken cancellationToken = default);
    Task<Result<ExtensionRequestDto>> RejectAsync(int requestId, DecideExtensionRequest request, CancellationToken cancellationToken = default);
}
