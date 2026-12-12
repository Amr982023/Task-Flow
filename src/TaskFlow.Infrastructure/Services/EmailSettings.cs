namespace TaskFlow.Infrastructure.Services;

public class EmailSettings
{
    public const string SectionName = "Email";

    /// <summary>When false, emails are only written to the log (default for development and tests).</summary>
    public bool Enabled { get; set; }

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@taskflow.local";
    public string FromName { get; set; } = "TaskFlow";
}
