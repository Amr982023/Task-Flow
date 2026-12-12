namespace TaskFlow.Domain.Common;

internal static class TextNormalizer
{
    public static string? Optional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
