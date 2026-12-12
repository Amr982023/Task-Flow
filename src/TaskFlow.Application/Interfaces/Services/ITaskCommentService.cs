using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface ITaskCommentService
{
    Task<Result<PagedResult<CommentDto>>> ListAsync(int taskId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<Result<CommentDto>> AddAsync(int taskId, CreateCommentRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int commentId, CancellationToken cancellationToken = default);
}
