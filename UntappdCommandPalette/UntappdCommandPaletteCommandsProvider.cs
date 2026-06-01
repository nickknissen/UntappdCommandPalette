using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Pages;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette;

public partial class UntappdCommandPaletteCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public UntappdCommandPaletteCommandsProvider()
    {
        DisplayName = "Untappd";
        Icon = Icons.App;

        var db = new UntappdDb();
        db.Initialize();
        var repository = new UntappdRepository(db);
        var sync = new UntappdSyncService(repository);

        _commands = [
            new CommandItem(new BeerSearchPage())
            {
                Title = "Search Beers",
                Subtitle = "Search Untappd",
                Icon = Icons.App,
            },
            new CommandItem(new VenuesPage(repository, sync))
            {
                Title = "Tracked Venues",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new UsersPage(repository, sync))
            {
                Title = "Tracked Users",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new BeersPage(repository))
            {
                Title = "Known Beers",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new ActivityPage(repository, sync))
            {
                Title = "Recent Activity",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new RssFeedsPage(repository, sync))
            {
                Title = "RSS Feeds",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new DiagnosticsPage(db, repository))
            {
                Title = "Diagnostics",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}
