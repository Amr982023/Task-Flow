using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IUserService
{
    Task<Result<PagedResult<UserDto>>> SearchAsync(UserQuery query, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> ChangeSystemRoleAsync(int id, ChangeSystemRoleRequest request, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> SetActiveAsync(int id, SetUserActiveRequest request, CancellationToken cancellationToken = default);

    /// <summary>Small active-user search used by pickers (add member, assign task).</summary>
    Task<Result<IReadOnlyList<UserSummaryDto>>> LookupAsync(string? search, CancellationToken cancellationToken = default);
}
