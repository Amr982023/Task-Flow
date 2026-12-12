using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IProjectMemberService
{
    Task<Result<IReadOnlyList<ProjectMemberDto>>> GetMembersAsync(int projectId, bool includeInactive, CancellationToken cancellationToken = default);
    Task<Result<ProjectMemberDto>> AddAsync(int projectId, AddProjectMemberRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectMemberDto>> ChangeRoleAsync(int projectId, int userId, ChangeMemberRoleRequest request, CancellationToken cancellationToken = default);
    Task<Result> RemoveAsync(int projectId, int userId, CancellationToken cancellationToken = default);
    Task<Result<ProjectMemberDto>> ReplaceManagerAsync(int projectId, ReplaceProjectManagerRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectMemberDto>> TransferAsync(int sourceProjectId, int userId, TransferMemberRequest request, CancellationToken cancellationToken = default);
}
