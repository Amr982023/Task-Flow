using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Activity;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IActivityLogService
{
    Task<Result<PagedResult<ActivityLogDto>>> SearchAsync(ActivityLogQuery query, CancellationToken cancellationToken = default);
}
