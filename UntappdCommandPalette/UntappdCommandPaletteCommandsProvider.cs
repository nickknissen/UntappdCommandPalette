using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Pages;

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

        _commands = [
            new CommandItem(new VenuesPage(repository))
            {
                Title = "Tracked Venues",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new UsersPage(repository))
            {
                Title = "Tracked Users",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
            new CommandItem(new DiagnosticsPage(db))
            {
                Title = "Diagnostics",
                Subtitle = "Untappd local collection",
                Icon = Icons.App,
            },
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}
