using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.ReadModels;

public sealed record TaskStatusCountReadModel(ProjectTaskStatus Status, int Count);
