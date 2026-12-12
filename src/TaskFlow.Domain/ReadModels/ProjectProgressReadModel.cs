namespace TaskFlow.Domain.ReadModels;

public sealed record ProjectProgressReadModel(
    int ProjectId,
    string ProjectName,
    int TotalTasks,
    int CompletedTasks,
    int CancelledTasks,
    int OverdueTasks);
