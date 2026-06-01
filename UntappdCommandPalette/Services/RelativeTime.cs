using System;
using System.Globalization;

namespace UntappdCommandPalette.Services;

/// <summary>
/// Formats a stored ISO 8601 ("O") UTC timestamp as a human-friendly
/// relative string such as "just now", "5 minutes ago", or "3 days ago".
/// Thresholds follow the common moment.js buckets so values don't inflate
/// at unit boundaries. Unparseable input is returned unchanged.
/// </summary>
internal static class RelativeTime
{
    public static string Humanize(string? timestamp, DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(timestamp)) return string.Empty;

        if (!DateTimeOffset.TryParse(
                timestamp,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var when))
        {
            return timestamp;
        }

        var delta = (now ?? DateTimeOffset.UtcNow) - when;
        if (delta < TimeSpan.Zero) delta = TimeSpan.Zero; // clock skew / future → treat as now

        if (delta.TotalSeconds < 45) return "just now";

        var minutes = delta.TotalMinutes;
        if (minutes < 1.5) return "1 minute ago";
        if (minutes < 45) return $"{(int)Math.Round(minutes)} minutes ago";

        var hours = delta.TotalHours;
        if (hours < 1.5) return "1 hour ago";
        if (hours < 22) return $"{(int)Math.Round(hours)} hours ago";

        var days = delta.TotalDays;
        if (days < 1.5) return "1 day ago";
        if (days < 26) return $"{(int)Math.Round(days)} days ago";

        var months = days / 30.0;
        if (months < 1.5) return "1 month ago";
        if (months < 11) return $"{(int)Math.Round(months)} months ago";

        var years = days / 365.0;
        if (years < 1.5) return "1 year ago";
        return $"{(int)Math.Round(years)} years ago";
    }
}
