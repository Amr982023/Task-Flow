using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.ReadModels;

public sealed record TaskPriorityCountReadModel(TaskPriority Priority, int Count);
