namespace TaskFlow.Infrastructure.BackgroundJobs;

public class HangfireSettings
{
    public const string SectionName = "Hangfire";

    /// <summary>Turn off to run without background jobs (integration tests, quick local runs).</summary>
    public bool Enabled { get; set; } = true;

    public int WorkerCount { get; set; } = 2;

    /// <summary>Basic-auth login for /hangfire. Leave empty to block the dashboard completely.</summary>
    public string DashboardUser { get; set; } = string.Empty;
    public string DashboardPassword { get; set; } = string.Empty;
}
