using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Commands;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class UsersPage : ListPage
{
    private readonly UntappdRepository _repository;
    private readonly UntappdSyncService _sync;

    public UsersPage(UntappdRepository repository, UntappdSyncService sync)
    {
        _repository = repository;
        _sync = sync;
        Icon = Icons.App;
        Title = "Tracked Users";
        Name = "Open";
        Id = "untappd.users";
        PlaceholderText = "Search tracked users";
    }

    public override IListItem[] GetItems()
    {
        var users = _repository.ListTrackedUsers();
        var items = users.Select(CreateItem).Cast<IListItem>().ToList();
        items.Insert(0, new ListItem(new FormPage(new AddUserFormContent(_repository), "Track User", "untappd.users.add"))
        {
            Title = "Track User",
            Subtitle = "Add an Untappd user RSS feed",
            Icon = Icons.App,
        });

        items.Insert(1, new ListItem(new PollDueFeedsCommand(_sync, "user", "Poll due user feeds"))
        {
            Title = "Poll Due User Feeds",
            Subtitle = "Refresh tracked user RSS feeds",
            Icon = Icons.App,
        });

        if (users.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No tracked users yet",
                Subtitle = "Use Track User to add one.",
                Icon = Icons.App,
            });
        }

        return items.ToArray();
    }

    private ListItem CreateItem(TrackedUser user)
    {
        var title = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Username : user.DisplayName;
        var tags = user.ConsecutiveFailures > 0
            ? new[] { new Tag("DEGRADED") { ToolTip = user.LastError ?? "Feed polling is failing" } }
            : System.Array.Empty<Tag>();

        var command = user.FeedId is null
            ? new CopyTextCommand(user.RssUrl) { Name = "Copy RSS URL" }
            : (ICommand)new PollFeedCommand(_sync, user.FeedId.Value, $"Poll {user.Username}");

        var profileUrl = $"https://untappd.com/user/{user.Username}";
        return new ListItem(command)
        {
            Title = title,
            Subtitle = $"@{user.Username}  {(user.LastPollSuccessAt is null ? "never polled" : "last success " + user.LastPollSuccessAt)}",
            Icon = Icons.App,
            Tags = tags,
            MoreCommands = [
                new CommandContextItem(new OpenExternalUrlCommand(profileUrl, "Open in Untappd")),
                new CommandContextItem(new CopyTextCommand(user.RssUrl) { Name = "Copy RSS URL" }),
                new CommandContextItem(new RemoveTrackingCommand(_repository, "user", user.Id, user.Username)),
            ],
        };
    }
}
