namespace ErpSystem.Application.Common;

public static class StringExtensions
{
    // An optional field that was left empty is saved as NULL, not as "".
    public static string? TrimToNull(this string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
