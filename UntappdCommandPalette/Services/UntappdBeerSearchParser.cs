using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace UntappdCommandPalette.Services;

/// <summary>
/// Parses the HTML of an Untappd beer search results page
/// (https://untappd.com/search?q=...&amp;type=beer) into structured results.
/// Ported from the reference scraper in <c>untappd-api</c>
/// (<c>parser.parse_search_beers</c>), keeping the same field set and adding
/// the label image URL so the palette can show a thumbnail.
/// </summary>
internal static partial class UntappdBeerSearchParser
{
    public static IReadOnlyList<BeerSearchResult> Parse(string html, int limit = 25)
    {
        if (string.IsNullOrEmpty(html)) return [];

        var results = new List<BeerSearchResult>();
        var seenUrls = new HashSet<string>(StringComparer.Ordinal);

        // Each result is a self-contained `<div class="beer-item ">` block.
        // Splitting on the marker isolates one beer per chunk; the sidebar
        // "Global Top Beers" uses `class="item"` (not `beer-item`) so it is
        // excluded. Per chunk we only take the first match of each field,
        // which belongs to that beer even though the final chunk runs to the
        // end of the document.
        var chunks = html.Split(["class=\"beer-item"], StringSplitOptions.None);
        for (var i = 1; i < chunks.Length; i++)
        {
            var result = ParseItem(chunks[i]);
            if (result is null) continue;
            if (!seenUrls.Add(result.Url)) continue;
            results.Add(result);
            if (results.Count >= limit) break;
        }

        return results;
    }

    private static BeerSearchResult? ParseItem(string itemHtml)
    {
        var nameMatch = NameRegex().Match(itemHtml);
        if (!nameMatch.Success) return null;

        var urlPath = nameMatch.Groups[1].Value;
        if (!int.TryParse(nameMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var untappdId))
        {
            return null;
        }

        var name = Clean(nameMatch.Groups[3].Value);
        if (name.Length == 0) return null;

        string? breweryName = null;
        var breweryMatch = BreweryRegex().Match(itemHtml);
        if (breweryMatch.Success)
        {
            var brewery = Clean(breweryMatch.Groups[1].Value);
            if (brewery.Length != 0 && !string.Equals(brewery, name, StringComparison.Ordinal))
            {
                breweryName = brewery;
            }
        }

        var styleMatch = StyleRegex().Match(itemHtml);
        var style = styleMatch.Success ? Clean(styleMatch.Groups[1].Value) : null;
        if (style is { Length: 0 }) style = null;

        var abvMatch = AbvRegex().Match(itemHtml);
        var abv = abvMatch.Success ? abvMatch.Groups[1].Value : null;

        var ibuMatch = IbuRegex().Match(itemHtml);
        var ibu = ibuMatch.Success ? ibuMatch.Groups[1].Value : null;

        double? rating = null;
        var ratingMatch = RatingRegex().Match(itemHtml);
        if (ratingMatch.Success &&
            double.TryParse(ratingMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedRating))
        {
            rating = parsedRating;
        }

        string? imageUrl = null;
        var imageMatch = ImageRegex().Match(itemHtml);
        if (imageMatch.Success)
        {
            imageUrl = WebUtility.HtmlDecode(imageMatch.Groups[1].Value).Trim();
            if (imageUrl.Length == 0) imageUrl = null;
        }

        return new BeerSearchResult(
            untappdId,
            name,
            breweryName,
            $"https://untappd.com{urlPath}",
            imageUrl,
            style,
            abv,
            ibu,
            rating);
    }

    private static string Clean(string value)
        => WhitespaceRegex().Replace(WebUtility.HtmlDecode(HtmlTagRegex().Replace(value, string.Empty)), " ").Trim();

    [GeneratedRegex(
        "<p[^>]*class=\"[^\"]*\\bname\\b[^\"]*\"[^>]*>\\s*<a[^>]*href=\"(/b/[^\"]+/(\\d+))\"[^>]*>(.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex NameRegex();

    [GeneratedRegex(
        "<p[^>]*class=\"[^\"]*\\bbrewery\\b[^\"]*\"[^>]*>\\s*<a[^>]*>(.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex BreweryRegex();

    [GeneratedRegex(
        "<p[^>]*class=\"[^\"]*\\bstyle\\b[^\"]*\"[^>]*>\\s*(.*?)\\s*</p>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex StyleRegex();

    [GeneratedRegex(
        "<p[^>]*class=\"[^\"]*\\babv\\b[^\"]*\"[^>]*>\\s*([\\d.]+)\\s*%",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex AbvRegex();

    [GeneratedRegex(
        "<p[^>]*class=\"[^\"]*\\bibu\\b[^\"]*\"[^>]*>\\s*([\\d,]+)",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex IbuRegex();

    [GeneratedRegex("data-rating=\"([\\d.]+)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RatingRegex();

    [GeneratedRegex(
        "<a[^>]*class=\"[^\"]*\\blabel\\b[^\"]*\"[^>]*>\\s*<img[^>]*src=\"([^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex ImageRegex();

    [GeneratedRegex("<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();
}

internal sealed record BeerSearchResult(
    int UntappdId,
    string Name,
    string? BreweryName,
    string Url,
    string? ImageUrl,
    string? Style,
    string? Abv,
    string? Ibu,
    double? Rating);
