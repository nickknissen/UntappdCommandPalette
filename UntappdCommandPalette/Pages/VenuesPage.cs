using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class VenuesPage : ListPage
{
    private readonly UntappdRepository _repository;
    private readonly UntappdSyncService _sync;

    public VenuesPage(UntappdRepository repository, UntappdSyncService sync)
    {
        _repository = repository;
        _sync = sync;
        Icon = Icons.App;
        Title = "Tracked Venues";
        Name = "Open";
        Id = "untappd.venues";
        PlaceholderText = "Search tracked venues";
    }

    public override IListItem[] GetItems()
    {
        var venues = _repository.ListTrackedVenues();
        var items = venues.Select(CreateItem).Cast<IListItem>().ToList();
        items.Insert(0, new ListItem(new FormPage(new AddVenueFormContent(_repository), "Track Venue", "untappd.venues.add"))
        {
            Title = "Track Venue",
            Subtitle = "Add an Untappd venue URL",
            Icon = Icons.App,
        });

        items.Insert(1, new ListItem(new PollDueFeedsCommand(_sync, "venue", "Poll due venue feeds"))
        {
            Title = "Poll Due Venue Feeds",
            Subtitle = "Refresh tracked venue RSS feeds",
            Icon = Icons.App,
        });

        if (venues.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No tracked venues yet",
                Subtitle = "Use Track Venue to add one.",
                Icon = Icons.App,
            });
        }

        return items.ToArray();
    }

    private ListItem CreateItem(TrackedVenue venue)
    {
        var tags = venue.ConsecutiveFailures > 0
            ? new[] { new Tag("DEGRADED") { ToolTip = venue.LastError ?? "Feed polling is failing" } }
            : venue.RssUrl is null
                ? new[] { new Tag("NO RSS") }
                : System.Array.Empty<Tag>();

        return new ListItem(new VenueAvailableBeersPage(_repository, _sync, venue))
        {
            Title = venue.Name,
            Subtitle = BuildSubtitle(venue),
            Icon = Icons.App,
            Tags = tags,
            MoreCommands = venue.FeedId is null
                ? [
                    new CommandContextItem(new OpenExternalUrlCommand(venue.Url, "Open in Untappd")),
                    new CommandContextItem(new CopyTextCommand(venue.Url) { Name = "Copy URL" }),
                    new CommandContextItem(new RemoveTrackingCommand(_repository, "venue", venue.Id, venue.Name)),
                ]
                : [
                    new CommandContextItem(new PollFeedCommand(_sync, venue.FeedId.Value, $"Poll {venue.Name}")),
                    new CommandContextItem(new OpenExternalUrlCommand(venue.Url, "Open in Untappd")),
                    new CommandContextItem(new CopyTextCommand(venue.Url) { Name = "Copy URL" }),
                    new CommandContextItem(new RemoveTrackingCommand(_repository, "venue", venue.Id, venue.Name)),
                ],
        };
    }

    private static string BuildSubtitle(TrackedVenue venue)
    {
        var id = venue.UntappdVenueId is null ? string.Empty : $"#{venue.UntappdVenueId}";
        var last = venue.LastPollSuccessAt is null ? "never polled" : "last success " + venue.LastPollSuccessAt;
        return string.Join("  ", new[] { id, last }.Where(x => x.Length > 0));
    }
}
