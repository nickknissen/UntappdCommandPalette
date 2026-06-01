using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class VenuesPage : ListPage
{
    private readonly UntappdRepository _repository;

    public VenuesPage(UntappdRepository repository)
    {
        _repository = repository;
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

    private static ListItem CreateItem(TrackedVenue venue)
    {
        var tags = venue.ConsecutiveFailures > 0
            ? new[] { new Tag("DEGRADED") { ToolTip = venue.LastError ?? "Feed polling is failing" } }
            : venue.RssUrl is null
                ? new[] { new Tag("NO RSS") }
                : System.Array.Empty<Tag>();

        return new ListItem(new CopyTextCommand(venue.Url) { Name = "Copy URL" })
        {
            Title = venue.Name,
            Subtitle = BuildSubtitle(venue),
            Icon = Icons.App,
            Tags = tags,
        };
    }

    private static string BuildSubtitle(TrackedVenue venue)
    {
        var id = venue.UntappdVenueId is null ? string.Empty : $"#{venue.UntappdVenueId}";
        var last = venue.LastPollSuccessAt is null ? "never polled" : "last success " + venue.LastPollSuccessAt;
        return string.Join("  ", new[] { id, last }.Where(x => x.Length > 0));
    }
}
