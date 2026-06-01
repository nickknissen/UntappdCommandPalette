using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class VenueAvailableBeersPage : ListPage
{
    private readonly UntappdRepository _repository;
    private readonly UntappdSyncService _sync;
    private readonly TrackedVenue _venue;

    public VenueAvailableBeersPage(UntappdRepository repository, UntappdSyncService sync, TrackedVenue venue)
    {
        _repository = repository;
        _sync = sync;
        _venue = venue;
        Icon = Icons.App;
        Title = venue.Name;
        Name = "Open";
        Id = "untappd.venue." + venue.Id.ToString(CultureInfo.InvariantCulture);
        ShowDetails = true;
        PlaceholderText = "Search available beers";
    }

    public override IListItem[] GetItems()
    {
        var beers = _repository.ListAvailableBeers(_venue.Id)
            .OrderBy(b => BucketRank(FreshnessBucket(b.LastSeenAt)))
            .ThenByDescending(b => ParseDate(b.LastSeenAt))
            .ToArray();
        var items = beers.Select(CreateItem).Cast<IListItem>().ToList();

        if (_venue.FeedId is not null)
        {
            items.Insert(0, new ListItem(new PollFeedCommand(_sync, _venue.FeedId.Value, "Poll " + _venue.Name))
            {
                Title = "Poll Venue Feed",
                Subtitle = "Refresh availability from Untappd RSS",
                Icon = Icons.App,
            });
        }

        if (beers.Length == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No available beers yet",
                Subtitle = "Poll the venue feed or match user activity to this venue.",
                Icon = Icons.App,
            });
        }

        return items.ToArray();
    }

    private static ListItem CreateItem(AvailableBeerRow beer)
    {
        var title = beer.BreweryName is null ? beer.BeerName : $"{beer.BeerName} — {beer.BreweryName}";
        var bucket = FreshnessBucket(beer.LastSeenAt);
        return new ListItem(new CopyTextCommand(title) { Name = "Copy beer" })
        {
            Title = title,
            Subtitle = $"{bucket} · {SourceLabel(beer.Source)} · last seen {RelativeTime.Humanize(beer.LastSeenAt)}" + (beer.DisplayUsername is null ? string.Empty : $" · {beer.DisplayUsername}"),
            Icon = Icons.App,
            Tags = [new Tag(bucket.ToUpperInvariant())],
            Details = BuildDetails(beer, bucket),
        };
    }

    private static Details BuildDetails(AvailableBeerRow beer, string bucket)
    {
        var meta = new List<IDetailsElement>(4)
        {
            Row("Freshness", $"{bucket} · last seen {RelativeTime.Humanize(beer.LastSeenAt)}"),
            Row("Source", SourceLabel(beer.Source)),
        };
        if (beer.DisplayUsername is not null) meta.Add(Row("Reported by", beer.DisplayUsername));

        return new Details
        {
            Title = beer.BeerName,
            Body = beer.BreweryName is null ? string.Empty : $"by **{beer.BreweryName}**",
            Metadata = meta.ToArray(),
        };
    }

    private static DetailsElement Row(string key, string value) => new()
    {
        Key = key,
        Data = new DetailsLink { Text = value },
    };

    private static string FreshnessBucket(string lastSeenAt)
    {
        var age = DateTimeOffset.UtcNow - ParseDate(lastSeenAt);
        if (age.TotalDays <= 2) return "Fresh";
        if (age.TotalDays <= 7) return "Likely";
        if (age.TotalDays <= 14) return "Stale";
        return "Old";
    }

    private static int BucketRank(string bucket) => bucket switch
    {
        "Fresh" => 0,
        "Likely" => 1,
        "Stale" => 2,
        _ => 3,
    };

    private static DateTimeOffset ParseDate(string value)
        => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : DateTimeOffset.MinValue;

    private static string SourceLabel(string source) => source switch
    {
        "venue-rss" => "venue RSS",
        "activity-auto-match" => "activity match",
        "activity-alias" => "venue alias",
        _ => source,
    };
}
