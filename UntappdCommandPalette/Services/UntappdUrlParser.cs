using System;
using System.Text.RegularExpressions;

namespace UntappdCommandPalette.Services;

internal static partial class UntappdUrlParser
{
    public static ParsedVenueUrl ParseVenueUrl(string url)
    {
        var match = VenueUrlRegex().Match(url.Trim());
        if (!match.Success)
        {
            return new ParsedVenueUrl(null, null, null);
        }

        var slug = Uri.UnescapeDataString(match.Groups["slug"].Value);
        var venueId = match.Groups["id"].Value;
        return new ParsedVenueUrl(venueId, slug, $"https://untappd.com/rss/venue/{venueId}");
    }

    public static string? ParseUsernameFromUserRssUrl(string url)
    {
        var match = UserRssRegex().Match(url.Trim());
        return match.Success ? Uri.UnescapeDataString(match.Groups["username"].Value) : null;
    }

    public static string? ParseCheckinId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var match = CheckinRegex().Match(url);
        return match.Success ? match.Groups["id"].Value : null;
    }

    public static bool IsAllowedRssUrl(string url)
    {
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttps
            && string.Equals(uri.Host, "untappd.com", StringComparison.OrdinalIgnoreCase)
            && uri.AbsolutePath.StartsWith("/rss/", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"^https://untappd\.com/v/(?<slug>[^/]+)/(?<id>\d+)(?:[/?#].*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VenueUrlRegex();

    [GeneratedRegex(@"^https://untappd\.com/rss/user/(?<username>[^/?#]+)(?:[?#].*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserRssRegex();

    [GeneratedRegex(@"/checkin/(?<id>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CheckinRegex();
}

internal sealed record ParsedVenueUrl(string? VenueId, string? Slug, string? RssUrl);
