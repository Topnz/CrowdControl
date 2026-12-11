using System.Globalization;

namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// Reads a time from ingestion-server. Java writes up to nine decimals ("…:24.413632500Z"), but
/// DateTimeOffset reads at most seven, so the extra digits are cut off first (mobile-app/app.js
/// does the same in parseTime()).
/// </summary>
public static class IngestionTime
{
    /// <summary>Reads the time, cutting decimals beyond seven.</summary>
    public static DateTimeOffset Parse(string value)
    {
        int dot = value.IndexOf('.');
        if (dot >= 0)
        {
            int end = dot + 1;
            while (end < value.Length && char.IsDigit(value[end]))
            {
                end++;
            }
            if (end - dot - 1 > 7)
            {
                value = value[..(dot + 8)] + value[end..];
            }
        }
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
