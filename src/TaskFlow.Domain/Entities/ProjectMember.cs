using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>
/// A user's role inside one project (composite key: ProjectId + UserId).
/// Members are never hard-deleted: removal is a soft remove so history stays valid.
/// </summary>
public class ProjectMember : IVersioned
{
    private ProjectMember() { }

    public int ProjectId { get; private set; }
    public int UserId { get; private set; }
    public ProjectRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime? LeftAt { get; private set; }
    public uint RowVersion { get; private set; }

    public static ProjectMember Create(int projectId, int userId, ProjectRole role, DateTime utcNow)
        => new()
        {
            ProjectId = projectId,
            UserId = userId,
            Role = role,
            IsActive = true,
            JoinedAt = utcNow
        };

    public Result ChangeRole(ProjectRole newRole)
    {
        if (!IsActive) return Result.Failure(ProjectMemberErrors.NotActive);
        if (!Enum.IsDefined(newRole)) return Result.Failure(ProjectMemberErrors.InvalidRole);

        Role = newRole;
        return Result.Success();
    }

    public Result Remove(DateTime utcNow)
    {
        if (!IsActive) return Result.Failure(ProjectMemberErrors.NotActive);

        IsActive = false;
        LeftAt = utcNow;
        return Result.Success();
    }

    /// <summary>Re-adds a previously removed member by reusing the same row.</summary>
    public Result Rejoin(ProjectRole role, DateTime utcNow)
    {
        if (IsActive) return Result.Failure(ProjectMemberErrors.AlreadyActive);
        if (!Enum.IsDefined(role)) return Result.Failure(ProjectMemberErrors.InvalidRole);

        Role = role;
        IsActive = true;
        JoinedAt = utcNow;
        LeftAt = null;
        return Result.Success();
    }
}
