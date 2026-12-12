using TaskFlow.Domain.Common;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>
/// Finish-to-Start dependency: the dependent task cannot start before the predecessor is completed.
/// Cycle prevention needs a graph query, so it is done in the service layer through the repository.
/// </summary>
public class TaskDependency
{
    private TaskDependency() { }

    public int ProjectId { get; private set; }
    public int PredecessorTaskId { get; private set; }
    public int DependentTaskId { get; private set; }

    public static Result<TaskDependency> Create(int projectId, int predecessorTaskId, int dependentTaskId)
    {
        if (predecessorTaskId == dependentTaskId) return ProjectTaskErrors.SelfDependency;

        return new TaskDependency
        {
            ProjectId = projectId,
            PredecessorTaskId = predecessorTaskId,
            DependentTaskId = dependentTaskId
        };
    }
}
