using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Filters;

public sealed record UserFilter(string? Search = null, bool? IsActive = null, SystemRole? SystemRole = null);
