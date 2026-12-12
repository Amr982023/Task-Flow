namespace TaskFlow.Infrastructure.Persistence.Repositories;

internal static class QueryHelpers
{
    /// <summary>Builds a case-insensitive "contains" pattern for ILIKE, escaping the LIKE wildcards typed by the user.</summary>
    public static string ContainsPattern(string search)
    {
        var escaped = search.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return $"%{escaped}%";
    }
}
