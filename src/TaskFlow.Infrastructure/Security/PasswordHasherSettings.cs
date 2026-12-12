namespace TaskFlow.Infrastructure.Security;

public class PasswordHasherSettings
{
    public const string SectionName = "PasswordHasher";

    /// <summary>BCrypt cost. Every +1 doubles the time a hash takes.</summary>
    public int WorkFactor { get; set; } = 10;
}
