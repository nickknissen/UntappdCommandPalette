using System;
using System.Collections.Generic;
using System.Net.Http;

namespace UntappdCommandPalette.Services;

/// <summary>
/// Fetches and parses Untappd beer search results. Untappd serves the
/// search page as server-rendered HTML, but only returns the full results
/// markup for a browser-like User-Agent, so we mirror the one used by the
/// reference <c>untappd-api</c> scraper.
/// </summary>
internal static class UntappdSearchService
{
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
        "AppleWebKit/537.36 (KHTML, like Gecko) " +
        "Chrome/120.0.0.0 Safari/537.36";

    // A single shared client per process is the documented HttpClient pattern;
    // mirrors UntappdSyncService.
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    public static IReadOnlyList<BeerSearchResult> SearchBeers(string query, int limit = 25)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];

        var url = $"https://untappd.com/search?q={Uri.EscapeDataString(query.Trim())}&type=beer&sort=";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(BrowserUserAgent);
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml");

        var response = Http.Send(request);
        response.EnsureSuccessStatusCode();
        var html = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        return UntappdBeerSearchParser.Parse(html, limit);
    }
}
