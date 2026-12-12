using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.DTOs.Users;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Application.Mapping;

public static class MappingExtensions
{
    public static UserDto ToDto(this User user)
        => new(user.Id, user.FullName, user.Email, user.Phone, user.SystemRole, user.IsActive, user.CreatedAt, user.RowVersion);

    public static UserSummaryDto ToSummaryDto(this User user)
        => new(user.Id, user.FullName, user.Email);

    public static ProjectDto ToDto(this Project project, ProjectRole? myRole, bool hasProjectManager)
        => new(project.Id, project.Name, project.Description, project.StartDate, project.EndDate, project.Status,
            project.CreatedAt, project.RowVersion, myRole, hasProjectManager);

    public static ProjectListItemDto ToDto(this ProjectListItemReadModel m)
        => new(m.Id, m.Name, m.Status, m.StartDate, m.EndDate, m.ProjectManagerName, m.ActiveMemberCount, m.TaskCount);

    public static ProjectMemberDto ToDto(this ProjectMemberReadModel m)
        => new(m.UserId, m.FullName, m.Email, m.Role, m.IsActive, m.JoinedAt, m.LeftAt);

    public static ProjectMemberDto ToDto(this ProjectMember member, User user)
        => new(member.UserId, user.FullName, user.Email, member.Role, member.IsActive, member.JoinedAt, member.LeftAt);

    public static TaskListItemDto ToDto(this TaskListItemReadModel m)
        => new(m.Id, m.ProjectId, m.ProjectName, m.Title, m.Priority, m.Status, m.DueDate, m.IsOverdue,
            m.CreatedBy, m.CreatedAt, m.Assignees.Select(a => new AssigneeDto(a.Id, a.FullName)).ToList());

    public static CommentDto ToDto(this TaskCommentReadModel m)
        => new(m.Id, m.TaskId, m.UserId, m.UserFullName, m.Content, m.CreatedAt);

    public static AttachmentDto ToDto(this TaskAttachment a, string uploadedByName)
        => new(a.Id, a.TaskId, a.UploadedBy, uploadedByName, a.FileName, a.ContentType, a.FileSize, a.UploadedAt);

    public static NotificationDto ToDto(this Notification n)
        => new(n.Id, n.ProjectId, n.TaskId, n.Type, n.Title, n.Message, n.IsRead, n.CreatedAt);

    public static ExtensionRequestDto ToDto(this ProjectExtensionRequest r, string requestedByName)
        => new(r.Id, r.ProjectId, r.RequestedBy, requestedByName, r.ProposedEndDate, r.Reason, r.Status,
            r.DecidedBy, r.DecisionReason, r.RequestedAt, r.DecidedAt, r.RowVersion);

    public static AssignmentRejectionDto ToDto(this TaskAssignmentRejection r, string taskTitle, string userName)
        => new(r.Id, r.ProjectId, r.TaskId, taskTitle, r.UserId, userName, r.Reason, r.Status,
            r.CreatedAt, r.HandledBy, r.HandledAt, r.RowVersion);

    public static ProjectProgressDto ToDto(this ProjectProgressReadModel m)
    {
        var countable = m.TotalTasks - m.CancelledTasks;
        var percent = countable <= 0 ? 0 : Math.Round(m.CompletedTasks * 100.0 / countable, 1);
        return new ProjectProgressDto(m.ProjectId, m.ProjectName, m.TotalTasks, m.CompletedTasks,
            m.CancelledTasks, m.OverdueTasks, percent);
    }

    public static StatusCountDto ToDto(this TaskStatusCountReadModel m) => new(m.Status, m.Count);

    public static PriorityCountDto ToDto(this TaskPriorityCountReadModel m) => new(m.Priority, m.Count);

    public static EmployeePerformanceDto ToDto(this EmployeeCompletionReadModel m)
        => new(m.UserId, m.FullName, m.CompletedTasks, m.OpenTasks);
}
