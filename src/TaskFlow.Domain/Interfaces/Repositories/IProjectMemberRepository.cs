using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IProjectMemberRepository
{
    /// <summary>Tracked row (active or not), used to change role / remove / rejoin.</summary>
    Task<ProjectMember?> GetAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    /// <summary>The user's role if he is an ACTIVE member of the project, otherwise null. Read-only, used by authorization.</summary>
    Task<ProjectRole?> GetActiveRoleAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectMemberReadModel>> GetMembersAsync(int projectId, bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>Tracked row of the current active Project Manager, or null if the project has none.</summary>
    Task<ProjectMember?> GetActiveManagerAsync(int projectId, CancellationToken cancellationToken = default);

    Task<int> CountActiveByRoleAsync(int projectId, ProjectRole role, CancellationToken cancellationToken = default);

    Task<bool> IsActiveMemberAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    /// <summary>True when every given user is an active member of the project (optionally with a specific role).</summary>
    Task<bool> AreAllActiveMembersAsync(
        int projectId,
        IReadOnlyCollection<int> userIds,
        ProjectRole? role = null,
        CancellationToken cancellationToken = default);

    /// <summary>Active Team Leaders and the Project Manager, used for notification fan-out.</summary>
    Task<IReadOnlyList<int>> GetActiveUserIdsByRoleAsync(int projectId, ProjectRole role, CancellationToken cancellationToken = default);

    /// <summary>True if the project has any member row at all (even soft-removed ones). Used by the project deletion rule.</summary>
    Task<bool> AnyForProjectAsync(int projectId, CancellationToken cancellationToken = default);

    Task AddAsync(ProjectMember member, CancellationToken cancellationToken = default);
}
