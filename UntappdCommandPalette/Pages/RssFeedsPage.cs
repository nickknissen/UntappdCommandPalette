using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class RssFeedsPage : ListPage
{
    private readonly UntappdRepository _repository;
    private readonly UntappdSyncService _sync;

    public RssFeedsPage(UntappdRepository repository, UntappdSyncService sync)
    {
        _repository = repository;
        _sync = sync;
        Icon = Icons.App;
        Title = "RSS Feeds";
        Name = "Open";
        Id = "untappd.rss-feeds";
        PlaceholderText = "Search feeds";
    }

    public override IListItem[] GetItems()
    {
        var feeds = _repository.ListRssFeeds();
        var items = feeds.Select(CreateItem).Cast<IListItem>().ToList();
        items.Insert(0, new ListItem(new PollDueFeedsCommand(_sync, null, "Poll all due feeds"))
        {
            Title = "Poll All Due Feeds",
            Subtitle = "Refresh tracked Untappd RSS feeds",
            Icon = Icons.App,
        });

        if (feeds.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No RSS feeds yet",
                Subtitle = "Track a venue or user to create a feed.",
                Icon = Icons.App,
            });
        }

        return items.ToArray();
    }

    private ListItem CreateItem(RssFeedStatusRow feed)
    {
        Tag[] tags = feed.Enabled
            ? feed.ConsecutiveFailures > 0
                ? [new Tag("DEGRADED") { ToolTip = feed.LastError ?? "Feed polling is failing" }]
                : [new Tag(feed.OwnerType.ToUpperInvariant())]
            : [new Tag("DISABLED")];

        return new ListItem(new PollFeedCommand(_sync, feed.Id, "Poll feed"))
        {
            Title = $"{feed.OwnerName} ({feed.OwnerType})",
            Subtitle = BuildSubtitle(feed),
            Icon = Icons.App,
            Tags = tags,
            MoreCommands = [new CommandContextItem(new CopyTextCommand(feed.RssUrl) { Name = "Copy RSS URL" })],
        };
    }

    private static string BuildSubtitle(RssFeedStatusRow feed)
    {
        var parts = new[]
        {
            feed.Enabled ? "enabled" : "disabled",
            $"every {feed.PollIntervalMinutes.ToString(CultureInfo.InvariantCulture)} min",
            feed.LastPollSuccessAt is null ? "never succeeded" : "success " + feed.LastPollSuccessAt,
            feed.LastError is null ? string.Empty : "error: " + feed.LastError,
        };
        return string.Join("  ·  ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
