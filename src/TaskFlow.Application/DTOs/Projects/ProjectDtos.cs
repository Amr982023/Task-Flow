using System.ComponentModel.DataAnnotations;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Projects;

public sealed record ProjectDto(
    int Id,
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? EndDate,
    ProjectStatus Status,
    DateTime CreatedAt,
    uint RowVersion,
    ProjectRole? MyRole,
    bool HasProjectManager);

public sealed record ProjectListItemDto(
    int Id,
    string Name,
    ProjectStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? ProjectManagerName,
    int ActiveMemberCount,
    int TaskCount);

public sealed record CreateProjectRequest(
    [Required, StringLength(150)] string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? EndDate,
    int? ProjectManagerId = null);

public sealed record UpdateProjectRequest(
    [Required, StringLength(150)] string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? EndDate,
    uint? RowVersion = null);

public sealed record ProjectActionRequest(uint? RowVersion = null);

public sealed record CompleteProjectRequest(bool CancelOpenTasks = false, uint? RowVersion = null);

public class ProjectQuery : PaginationParams
{
    public string? Search { get; set; }
    public ProjectStatus? Status { get; set; }
}

// ----- members -----

public sealed record ProjectMemberDto(
    int UserId,
    string FullName,
    string Email,
    ProjectRole Role,
    bool IsActive,
    DateTime JoinedAt,
    DateTime? LeftAt);

public sealed record AddProjectMemberRequest(int UserId, ProjectRole Role);

public sealed record ChangeMemberRoleRequest(ProjectRole Role, uint? RowVersion = null);

public sealed record ReplaceProjectManagerRequest(int UserId);

public sealed record TransferMemberRequest(int TargetProjectId, ProjectRole Role);

// ----- extension requests -----

public sealed record ExtensionRequestDto(
    int Id,
    int ProjectId,
    int RequestedBy,
    string RequestedByName,
    DateOnly ProposedEndDate,
    string Reason,
    ExtensionRequestStatus Status,
    int? DecidedBy,
    string? DecisionReason,
    DateTime RequestedAt,
    DateTime? DecidedAt,
    uint RowVersion);

public sealed record CreateExtensionRequest(
    DateOnly ProposedEndDate,
    [Required, StringLength(2000)] string Reason);

public sealed record DecideExtensionRequest(
    [StringLength(2000)] string? DecisionReason = null,
    uint? RowVersion = null);
