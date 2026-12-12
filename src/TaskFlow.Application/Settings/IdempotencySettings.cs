namespace TaskFlow.Application.Settings;

public class IdempotencySettings
{
    public const string SectionName = "Idempotency";

    public int KeyLifetimeHours { get; set; } = 24;
}
