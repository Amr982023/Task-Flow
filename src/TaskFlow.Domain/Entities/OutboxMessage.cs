using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Entities;

/// <summary>
/// An event written in the same transaction as the business change.
/// A background job reads unprocessed rows and delivers them (e.g. sends the email).
/// </summary>
public class OutboxMessage : BaseEntity
{
    public const int ErrorMaxLength = 2000;

    private OutboxMessage() { }

    public string Type { get; private set; } = null!;

    /// <summary>JSON text (stored as jsonb).</summary>
    public string Payload { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    public bool IsProcessed => ProcessedAt.HasValue;

    public static OutboxMessage Create(string type, string payloadJson, DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);

        return new OutboxMessage
        {
            Type = type,
            Payload = payloadJson,
            OccurredAt = utcNow
        };
    }

    public void MarkProcessed(DateTime utcNow)
    {
        ProcessedAt = utcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        RetryCount++;
        Error = error.Length > ErrorMaxLength ? error[..ErrorMaxLength] : error;
    }
}
