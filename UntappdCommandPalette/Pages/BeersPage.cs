using System.Globalization;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Pages;

internal sealed partial class BeersPage : ListPage
{
    private readonly UntappdRepository _repository;

    public BeersPage(UntappdRepository repository)
    {
        _repository = repository;
        Icon = Icons.App;
        Title = "Known Beers";
        Name = "Open";
        Id = "untappd.beers";
        PlaceholderText = "Search known beers";
    }

    public override IListItem[] GetItems()
    {
        var beers = _repository.ListKnownBeers();
        if (beers.Count == 0)
        {
            return [new ListItem(new NoOpCommand())
            {
                Title = "No known beers yet",
                Subtitle = "Poll tracked feeds to discover beers.",
                Icon = Icons.App,
            }];
        }

        return beers.Select(CreateItem).Cast<IListItem>().ToArray();
    }

    private static ListItem CreateItem(KnownBeerRow beer)
    {
        var title = beer.BreweryName is null ? beer.BeerName : $"{beer.BeerName} — {beer.BreweryName}";
        var checkins = beer.CheckinCount.ToString(CultureInfo.InvariantCulture) + " check-in" + (beer.CheckinCount == 1 ? string.Empty : "s");
        var lastSeen = beer.LastSeenAt is null ? string.Empty : " · last seen " + RelativeTime.Humanize(beer.LastSeenAt);
        return new ListItem(new CopyTextCommand(title) { Name = "Copy beer" })
        {
            Title = title,
            Subtitle = checkins + lastSeen,
            Icon = Icons.App,
        };
    }
}
