using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

public class TaskComment : BaseEntity
{
    public const int ContentMaxLength = 4000;

    private TaskComment() { }

    public int ProjectId { get; private set; }
    public int TaskId { get; private set; }
    public int UserId { get; private set; }
    public string Content { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public static Result<TaskComment> Create(int projectId, int taskId, int userId, string content, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(content)) return ProjectTaskErrors.CommentRequired;
        if (content.Trim().Length > ContentMaxLength) return ProjectTaskErrors.CommentTooLong;

        return new TaskComment
        {
            ProjectId = projectId,
            TaskId = taskId,
            UserId = userId,
            Content = content.Trim(),
            CreatedAt = utcNow
        };
    }
}
