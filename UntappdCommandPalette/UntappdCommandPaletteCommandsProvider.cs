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

        _commands = [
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
