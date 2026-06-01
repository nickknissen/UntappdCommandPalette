using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace UntappdCommandPalette.Services;

internal static partial class UntappdRssParser
{
    public static IReadOnlyList<ParsedCheckin> ParseFeed(string xml, string sourceType, int? sourceVenueId = null)
    {
        var doc = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
        return doc.Descendants("item")
            .Select(item => ParseItem(item, sourceType, sourceVenueId))
            .Where(item => item is not null)
            .Cast<ParsedCheckin>()
            .ToArray();
    }

    public static ParsedCheckin? ParseItem(XElement item, string sourceType, int? sourceVenueId = null)
    {
        var title = WebUtility.HtmlDecode(ReadElement(item, "title") ?? string.Empty).Trim();
        var link = WebUtility.HtmlDecode(ReadElement(item, "link") ?? string.Empty).Trim();
        var guid = WebUtility.HtmlDecode(ReadElement(item, "guid") ?? string.Empty).Trim();
        var description = ReadElement(item, "description") ?? string.Empty;
        var pubDate = WebUtility.HtmlDecode(ReadElement(item, "pubDate") ?? string.Empty).Trim();

        if (title.Length == 0) return null;

        var parsedTitle = ParseTitle(title);
        if (parsedTitle is null) return null;

        var checkinId = UntappdUrlParser.ParseCheckinId(link) ?? UntappdUrlParser.ParseCheckinId(guid);
        var occurredAt = DateTimeOffset.TryParse(pubDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate)
            ? parsedDate.UtcDateTime
            : DateTime.UtcNow;

        var cleanDescription = WebUtility.HtmlDecode(description).Trim();
        var photoUrl = ExtractPhotoUrl(description);
        var rating = ExtractRating(cleanDescription);
        var comment = CleanComment(cleanDescription, rating is not null);

        return new ParsedCheckin(
            checkinId,
            link.Length == 0 ? null : link,
            parsedTitle.DisplayUsername,
            parsedTitle.BeerName,
            parsedTitle.BreweryName,
            parsedTitle.VenueName,
            IsHomeLocation(parsedTitle.VenueName),
            rating,
            string.IsNullOrWhiteSpace(comment) ? null : comment,
            photoUrl,
            occurredAt,
            title,
            sourceType,
            sourceVenueId);
    }

    public static ParsedCheckinTitle? ParseTitle(string title)
    {
        const string marker = " is drinking ";
        var markerIndex = title.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex <= 0) return null;

        var displayUsername = title[..markerIndex].Trim();
        var rest = title[(markerIndex + marker.Length)..].Trim();

        string? venueName = null;
        var atIndex = rest.LastIndexOf(" at ", StringComparison.OrdinalIgnoreCase);
        if (atIndex >= 0)
        {
            venueName = rest[(atIndex + 4)..].Trim();
            rest = rest[..atIndex].Trim();
        }

        string? breweryName = null;
        var byIndex = rest.LastIndexOf(" by ", StringComparison.OrdinalIgnoreCase);
        if (byIndex >= 0)
        {
            breweryName = rest[(byIndex + 4)..].Trim();
            rest = rest[..byIndex].Trim();
        }

        var beerName = ArticleRegex().Replace(rest, string.Empty).Trim();
        return beerName.Length == 0
            ? null
            : new ParsedCheckinTitle(displayUsername, beerName, EmptyToNull(breweryName), EmptyToNull(venueName));
    }

    private static string? ReadElement(XElement item, string localName)
        => item.Elements().FirstOrDefault(e => e.Name.LocalName == localName)?.Value;

    private static string? EmptyToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsHomeLocation(string? venueName)
        => string.Equals(venueName?.Trim(), "Untappd at Home", StringComparison.OrdinalIgnoreCase);

    private static string? ExtractPhotoUrl(string description)
    {
        var match = PhotoRegex().Match(description);
        return match.Success ? WebUtility.HtmlDecode(match.Groups["url"].Value) : null;
    }

    private static double? ExtractRating(string description)
    {
        var match = RatingRegex().Match(description);
        if (!match.Success) return null;
        return double.TryParse(match.Groups["rating"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var rating)
            ? rating
            : null;
    }

    private static string CleanComment(string description, bool hadRating)
    {
        var text = HtmlTagRegex().Replace(description, " ");
        text = WebUtility.HtmlDecode(text);
        text = PhotoCropUrlRegex().Replace(text, " ");
        if (hadRating)
        {
            text = RatingRegex().Replace(text, " ");
        }

        return WhitespaceRegex().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"^(?:a|an)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ArticleRegex();

    [GeneratedRegex("src=\"(?<url>[^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PhotoRegex();

    [GeneratedRegex(@"\((?<rating>\d+(?:\.\d+)?)/5\s+Stars\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RatingRegex();

    [GeneratedRegex(@"<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"https://images\.untp\.beer/\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PhotoCropUrlRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();
}

internal sealed record ParsedCheckin(
    string? CheckinId,
    string? CheckinUrl,
    string DisplayUsername,
    string BeerName,
    string? BreweryName,
    string? VenueName,
    bool IsHomeLocation,
    double? Rating,
    string? Comment,
    string? PhotoUrl,
    DateTime OccurredAt,
    string RawTitle,
    string SourceType,
    int? SourceVenueId);

internal sealed record ParsedCheckinTitle(
    string DisplayUsername,
    string BeerName,
    string? BreweryName,
    string? VenueName);
