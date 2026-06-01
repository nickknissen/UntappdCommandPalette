using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class UsersPage : ListPage
{
    private readonly UntappdRepository _repository;

    public UsersPage(UntappdRepository repository)
    {
        _repository = repository;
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

    private static ListItem CreateItem(TrackedUser user)
    {
        var title = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Username : user.DisplayName;
        var tags = user.ConsecutiveFailures > 0
            ? new[] { new Tag("DEGRADED") { ToolTip = user.LastError ?? "Feed polling is failing" } }
            : System.Array.Empty<Tag>();

        return new ListItem(new CopyTextCommand(user.RssUrl) { Name = "Copy RSS URL" })
        {
            Title = title,
            Subtitle = $"@{user.Username}  {(user.LastPollSuccessAt is null ? "never polled" : "last success " + user.LastPollSuccessAt)}",
            Icon = Icons.App,
            Tags = tags,
        };
    }
}
