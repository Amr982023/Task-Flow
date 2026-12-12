namespace TaskFlow.Infrastructure.Security;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>Signing key. At least 32 characters. Never commit the real value: use user-secrets or an environment variable.</summary>
    public string Secret { get; set; } = string.Empty;

    public string Issuer { get; set; } = "TaskFlow";

    public string Audience { get; set; } = "TaskFlow.Client";

    public int ExpiryMinutes { get; set; } = 60;
}
