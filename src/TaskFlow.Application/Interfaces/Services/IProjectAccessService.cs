using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.Interfaces.Services;

/// <summary>
/// One project as the current user sees it: the project's basics plus what this user may do in it.
/// Services get it from <see cref="IProjectAccessService.GetContextAsync"/> and read the flags directly.
/// </summary>
public sealed record ProjectContext(
    int ProjectId,
    string Name,
    ProjectStatus Status,
    bool HasManager,
    int UserId,
    bool IsAdmin,
    ProjectRole? Role)
{
    public bool IsActive => Status == ProjectStatus.Active;

    public bool IsProjectManager => Role == ProjectRole.ProjectManager;
    public bool IsTeamLeader => Role == ProjectRole.TeamLeader;
    public bool IsEmployee => Role == ProjectRole.Employee;

    public bool CanManageMembers => IsAdmin || IsProjectManager;
    public bool CanManageTasks => IsAdmin || IsProjectManager || IsTeamLeader;
    public bool CanViewProjectReports => IsAdmin || IsProjectManager || IsTeamLeader;
}

/// <summary>Role-based and project-based authorization lookups (cached).</summary>
public interface IProjectAccessService
{
    /// <summary>The project and the current user's rights in it. Fails with NotFound, or "not a member" (Admin is always allowed).</summary>
    Task<Result<ProjectContext>> GetContextAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>The user's active role in the project, or null.</summary>
    Task<ProjectRole?> GetMemberRoleAsync(int projectId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the cached data after a change. Pass the user id when that user's role or membership changed;
    /// without it only the project's own data (status, "has a Project Manager") is cleared.
    /// </summary>
    Task InvalidateAsync(int projectId, int? userId = null, CancellationToken cancellationToken = default);
}
