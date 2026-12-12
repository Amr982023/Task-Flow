using TaskFlow.Application.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Activity;

public sealed record ActivityLogDto(
    int Id,
    int ActorUserId,
    string ActorName,
    int? ProjectId,
    int? TaskId,
    ActivityAction Action,
    string? Details,
    string? Reason,
    DateTime CreatedAt);

public class ActivityLogQuery : PaginationParams
{
    public int? ProjectId { get; set; }
    public int? TaskId { get; set; }
    public int? ActorUserId { get; set; }
    public ActivityAction? Action { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
