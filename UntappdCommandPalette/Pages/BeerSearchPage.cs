using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

/// <summary>
/// Searches Untappd for beers as the user types and renders each hit as a
/// list item, with the beer label and details in the side pane. Results come
/// from scraping the public search page, so we debounce keystrokes to avoid
/// hammering Untappd and run the (blocking) HTTP fetch off the UI thread.
/// </summary>
// Page lifetime equals process lifetime (held in the provider's _commands
// array) and ListPage has no Dispose hook, so the debounce Timer never needs
// releasing — it dies with the process.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Page lifetime equals process lifetime; ListPage has no Dispose hook.")]
internal sealed partial class BeerSearchPage : DynamicListPage
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(400);

    private readonly Timer _debounce;
    private readonly object _gate = new();

    private string _query = string.Empty;
    private IReadOnlyList<BeerSearchResult> _results = [];
    private string? _error;

    public BeerSearchPage()
    {
        Icon = Icons.App;
        Title = "Search Beers";
        Name = "Search";
        Id = "untappd.search.beers";
        ShowDetails = true;
        PlaceholderText = "Search Untappd for beers";
        _debounce = new Timer(_ => RunSearch(), state: null, dueTime: Timeout.Infinite, period: Timeout.Infinite);
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        var query = (newSearch ?? string.Empty).Trim();
        lock (_gate)
        {
            if (string.Equals(query, _query, StringComparison.Ordinal)) return;
            _query = query;
        }

        if (query.Length == 0)
        {
            _debounce.Change(Timeout.Infinite, Timeout.Infinite);
            lock (_gate)
            {
                _results = [];
                _error = null;
            }
            IsLoading = false;
            RaiseItemsChanged(0);
            return;
        }

        IsLoading = true;
        _debounce.Change(DebounceDelay, Timeout.InfiniteTimeSpan);
        RaiseItemsChanged(0);
    }

    private void RunSearch()
    {
        string query;
        lock (_gate) { query = _query; }
        if (query.Length == 0)
        {
            IsLoading = false;
            return;
        }

        IReadOnlyList<BeerSearchResult> results = [];
        string? error = null;
        try
        {
            results = UntappdSearchService.SearchBeers(query, limit: 25);
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }

        lock (_gate)
        {
            // A newer keystroke superseded this fetch — drop the stale result.
            if (!string.Equals(query, _query, StringComparison.Ordinal)) return;
            _results = results;
            _error = error;
        }

        IsLoading = false;
        try { RaiseItemsChanged(0); } catch { /* page may have been closed */ }
    }

    public override IListItem[] GetItems()
    {
        string query;
        IReadOnlyList<BeerSearchResult> results;
        string? error;
        lock (_gate)
        {
            query = _query;
            results = _results;
            error = _error;
        }

        if (query.Length == 0)
        {
            return [new ListItem(new NoOpCommand())
            {
                Title = "Search Untappd for beers",
                Subtitle = "Start typing a beer name above.",
                Icon = Icons.App,
            }];
        }

        if (error is not null)
        {
            return [new ListItem(new NoOpCommand())
            {
                Title = "Search failed",
                Subtitle = error,
                Icon = Icons.App,
            }];
        }

        if (results.Count == 0)
        {
            return [new ListItem(new NoOpCommand())
            {
                Title = IsLoading ? "Searching…" : $"No beers found for \"{query}\"",
                Subtitle = IsLoading ? "Querying Untappd." : "Try a different search term.",
                Icon = Icons.App,
            }];
        }

        return results.Select(CreateItem).Cast<IListItem>().ToArray();
    }

    private static ListItem CreateItem(BeerSearchResult beer)
    {
        var icon = beer.ImageUrl is null ? Icons.App : new IconInfo(beer.ImageUrl);

        return new ListItem(new OpenExternalUrlCommand(beer.Url, "Open on Untappd"))
        {
            Title = beer.Name,
            Subtitle = BuildSubtitle(beer),
            Icon = icon,
            Tags = BuildTags(beer),
            Details = BuildDetails(beer, icon),
            MoreCommands =
            [
                new CommandContextItem(new CopyTextCommand(beer.Name) { Name = "Copy beer name" }),
                new CommandContextItem(new CopyTextCommand(beer.Url) { Name = "Copy Untappd URL" }),
            ],
        };
    }

    private static string BuildSubtitle(BeerSearchResult beer)
    {
        var parts = new List<string>(3);
        if (beer.BreweryName is not null) parts.Add(beer.BreweryName);
        if (beer.Style is not null) parts.Add(beer.Style);
        if (beer.Abv is not null) parts.Add($"{beer.Abv}% ABV");
        return string.Join(" · ", parts);
    }

    private static ITag[] BuildTags(BeerSearchResult beer)
    {
        if (beer.Rating is not { } rating) return [];
        return [new Tag(rating.ToString("0.00", CultureInfo.InvariantCulture)) { ToolTip = "Untappd rating" }];
    }

    private static Details BuildDetails(BeerSearchResult beer, IconInfo icon)
    {
        var meta = new List<IDetailsElement>(5);
        if (beer.BreweryName is not null) meta.Add(Row("Brewery", beer.BreweryName));
        if (beer.Style is not null) meta.Add(Row("Style", beer.Style));
        if (beer.Abv is not null) meta.Add(Row("ABV", $"{beer.Abv}%"));
        if (beer.Ibu is not null) meta.Add(Row("IBU", beer.Ibu));
        if (beer.Rating is { } rating) meta.Add(Row("Rating", rating.ToString("0.00", CultureInfo.InvariantCulture) + " / 5"));
        meta.Add(new DetailsElement
        {
            Key = "Untappd",
            Data = new DetailsLink(beer.Url, "View on Untappd"),
        });

        var body = beer.BreweryName is null ? string.Empty : $"by **{beer.BreweryName}**";

        return new Details
        {
            HeroImage = icon,
            Title = beer.Name,
            Body = body,
            Metadata = meta.ToArray(),
        };
    }

    private static DetailsElement Row(string key, string value) => new()
    {
        Key = key,
        Data = new DetailsLink { Text = value },
    };
}
