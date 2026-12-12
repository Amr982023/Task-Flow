namespace TaskFlow.Domain.Entities;

/// <summary>Links a task to an assigned member (composite key: ProjectId + TaskId + UserId).</summary>
public class TaskAssignee
{
    private TaskAssignee() { }

    public int ProjectId { get; private set; }
    public int TaskId { get; private set; }
    public int UserId { get; private set; }
    public DateTime AssignedAt { get; private set; }

    public static TaskAssignee Create(int projectId, int taskId, int userId, DateTime utcNow)
        => new()
        {
            ProjectId = projectId,
            TaskId = taskId,
            UserId = userId,
            AssignedAt = utcNow
        };
}
