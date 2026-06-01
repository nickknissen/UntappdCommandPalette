using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class DiagnosticsPage : ListPage
{
    private readonly UntappdDb _db;
    private readonly UntappdRepository _repository;

    public DiagnosticsPage(UntappdDb db, UntappdRepository repository)
    {
        _db = db;
        _repository = repository;
        Icon = Icons.App;
        Title = "Untappd Diagnostics";
        Name = "Open";
        Id = "untappd.diagnostics";
    }

    public override IListItem[] GetItems()
    {
        _db.Initialize();
        var summary = _db.GetSummary();

        return [
            new ListItem(new FormPage(new ResetCollectionFormContent(_repository), "Reset Local Collection", "untappd.reset"))
            {
                Title = "Reset Local Collection",
                Subtitle = "Danger: removes all local Untappd data",
                Icon = Icons.App,
            },
            Row("Database", _db.DatabasePath),
            Row("Schema version", summary.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Row("Tracked venues", summary.TrackedVenueCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Row("Tracked users", summary.TrackedUserCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Row("Known beers", summary.KnownBeerCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Row("Activity events", summary.ActivityEventCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Row("Available beers", summary.AvailableBeerCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        ];
    }

    private static ListItem Row(string title, string value) =>
        new(new CopyTextCommand(value) { Name = "Copy value" })
        {
            Title = title,
            Subtitle = value,
            Icon = Icons.App,
        };
}
