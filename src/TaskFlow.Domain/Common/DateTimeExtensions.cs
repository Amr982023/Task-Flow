namespace TaskFlow.Domain.Common;

public static class DateTimeExtensions
{
    /// <summary>
    /// Npgsql only accepts UTC values for timestamptz columns.
    /// Local values are converted; Unspecified values are treated as UTC.
    /// </summary>
    public static DateTime ToUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static DateTime? ToUtc(this DateTime? value) => value?.ToUtc();
}
