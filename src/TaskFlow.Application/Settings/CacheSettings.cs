namespace TaskFlow.Application.Settings;

public class CacheSettings
{
    public const string SectionName = "Cache";

    /// <summary>Master switch. When false every read goes to the database.</summary>
    public bool Enabled { get; set; } = true;

    public string KeyPrefix { get; set; } = "taskflow";

    public int DefaultTtlMinutes { get; set; } = 5;

    /// <summary>Random extra time added to every TTL (percentage of the TTL) so keys do not expire together.</summary>
    public int JitterPercent { get; set; } = 10;
}
