using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Filters;

public sealed record ActivityLogFilter(
    int? ProjectId = null,
    int? TaskId = null,
    int? ActorUserId = null,
    ActivityAction? Action = null,
    DateTime? From = null,
    DateTime? To = null);
