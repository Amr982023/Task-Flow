namespace TaskFlow.Domain.ReadModels;

public sealed record EmployeeCompletionReadModel(int UserId, string FullName, int CompletedTasks, int OpenTasks);
