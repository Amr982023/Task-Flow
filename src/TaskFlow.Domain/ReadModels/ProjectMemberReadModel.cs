using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.ReadModels;

public sealed record ProjectMemberReadModel(
    int UserId,
    string FullName,
    string Email,
    ProjectRole Role,
    bool IsActive,
    DateTime JoinedAt,
    DateTime? LeftAt);
