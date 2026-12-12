namespace TaskFlow.Infrastructure.Persistence;

public class SeedSettings
{
    public const string SectionName = "Seed";

    /// <summary>The first Admin is created at startup when there is no Admin yet. Leave empty to skip.</summary>
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public string AdminFullName { get; set; } = "System Administrator";
}
