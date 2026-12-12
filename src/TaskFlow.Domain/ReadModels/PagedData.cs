namespace TaskFlow.Domain.ReadModels;

/// <summary>One page of data plus the total number of matching rows.</summary>
public sealed record PagedData<T>(IReadOnlyList<T> Items, int TotalCount);
