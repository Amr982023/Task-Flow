namespace TaskFlow.Application.Settings;

public class BackgroundJobSettings
{
    public const string SectionName = "BackgroundJobs";

    public int OutboxBatchSize { get; set; } = 50;
    public int OutboxMaxRetries { get; set; } = 5;
    public int OutboxRetentionDays { get; set; } = 7;

    public int DueSoonWindowHours { get; set; } = 24;
    public int ReminderBatchSize { get; set; } = 200;
}
