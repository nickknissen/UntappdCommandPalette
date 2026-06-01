using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class ActivityPage : ListPage
{
    private readonly UntappdRepository _repository;
    private readonly UntappdSyncService _sync;

    public ActivityPage(UntappdRepository repository, UntappdSyncService sync)
    {
        _repository = repository;
        _sync = sync;
        Icon = Icons.App;
        Title = "Recent Activity";
        Name = "Open";
        Id = "untappd.activity";
        PlaceholderText = "Search activity";
    }

    public override IListItem[] GetItems()
    {
        var events = _repository.ListActivityEvents();
        var items = events.Select(CreateItem).Cast<IListItem>().ToList();
        items.Insert(0, new ListItem(new PollDueFeedsCommand(_sync, null, "Poll all due feeds"))
        {
            Title = "Poll All Due Feeds",
            Subtitle = "Refresh tracked Untappd RSS feeds",
            Icon = Icons.App,
        });

        if (events.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No activity yet",
                Subtitle = "Add a venue or user, then poll due feeds.",
                Icon = Icons.App,
            });
        }

        return items.ToArray();
    }

    private static ListItem CreateItem(ActivityEventRow row)
    {
        var title = row.BreweryName is null ? row.BeerName : $"{row.BeerName} — {row.BreweryName}";
        var who = string.IsNullOrWhiteSpace(row.DisplayUsername) ? "Someone" : row.DisplayUsername;
        var where = string.IsNullOrWhiteSpace(row.VenueName) ? string.Empty : $" at {row.VenueName}";
        var rating = row.Rating is null ? string.Empty : $"  ★ {row.Rating.Value.ToString("0.#", CultureInfo.InvariantCulture)}";
        var tags = row.VenueName == "Untappd at Home" ? new[] { new Tag("HOME") } : System.Array.Empty<Tag>();

        return new ListItem(new CopyTextCommand(title) { Name = "Copy beer" })
        {
            Title = title,
            Subtitle = $"{who}{where}{rating}  {RelativeTime.Humanize(row.OccurredAt)}",
            Icon = Icons.App,
            Tags = tags,
        };
    }
}
