using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Filters;

public sealed record ProjectFilter(string? Search = null, ProjectStatus? Status = null);
