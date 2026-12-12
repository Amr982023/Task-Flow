namespace TaskFlow.Application.Caching;

public static class CacheKeys
{
    /// <summary>The active role of a user inside a project (checked on almost every request).</summary>
    public static string MemberRole(int projectId, int userId) => $"member-role:{projectId}:{userId}";

    /// <summary>Name, status and "has a Project Manager" flag of a project.</summary>
    public static string ProjectBasics(int projectId) => $"project-basics:{projectId}";
}
