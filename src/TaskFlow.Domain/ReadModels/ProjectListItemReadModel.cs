using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.ReadModels;

public sealed record ProjectListItemReadModel(
    int Id,
    string Name,
    ProjectStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? ProjectManagerName,
    int ActiveMemberCount,
    int TaskCount);
