# Untappd Command Palette

A PowerToys Command Palette extension for [Untappd](https://untappd.com): search
for beers, and track your favourite venues and users in a local collection — all
from CmdPal.

## Features

- **Search beers** on Untappd as you type, with the beer label and details
  (brewery, style, ABV, IBU, rating) shown in the side pane
- Track **venues** and **users** and build a **Local Collection** on your machine
- Import check-in **activity** from Untappd RSS feeds
- Discover **known beers** and **known breweries** from that activity
- See which beers are **available at a venue**, ranked by freshness
  (Fresh / Likely / Stale / Old)
- Monitor **feed health** and poll feeds on demand
- Everything is stored locally — tracked data and history stay available offline

## How it works

The extension keeps a local SQLite database as its authoritative **Local
Collection** — it is the source of truth, not a cache of a remote server.

- **Beer search** scrapes the public Untappd search page
  (`https://untappd.com/search?q=…&type=beer`) and renders results inline.
- **Tracking** imports check-ins from Untappd RSS feeds
  (`https://untappd.com/rss/venue/{id}` and `/rss/user/{username}`). Feeds are
  polled opportunistically when you open a relevant page, or on demand.
- Pages render local data first, then offer refresh actions — opening a page
  never blocks on the network.

Only Untappd HTTPS URLs are ever fetched.

The database lives at:

```text
%LOCALAPPDATA%\UntappdCommandPalette\untappd.db
```

## Top-level commands

- **Search Beers** — search Untappd for beers and open them in the browser
- **Tracked Venues** — venues you monitor; open one to see its available beers
- **Tracked Users** — users you monitor via their activity feed
- **Known Beers** — beers discovered from tracked activity
- **Recent Activity** — imported check-ins
- **RSS Feeds** — feed health, with per-feed and poll-all-due actions
- **Diagnostics** — database info and **Reset Local Collection**

Adding a venue or user creates the matching RSS feed automatically when the URL
contains a numeric venue ID or a `/rss/user/{username}` path.

## Requirements

- **Windows 10 2004+** or **Windows 11**
- Microsoft PowerToys with **Command Palette** support
- An internet connection (the extension talks only to `untappd.com`)

## Installation

### Build from source

See [docs/development.md](docs/development.md) for full build, sign, and deploy
instructions. The short version:

```powershell
dotnet build .\UntappdCommandPalette.sln -c Debug
```

### Sideload a signed MSIX

```powershell
.\UntappdCommandPalette\build-msix.ps1 -Version 0.1.0 -Platforms x64
Add-AppxPackage .\UntappdCommandPalette\bin\Release\msix\UntappdCommandPalette_0.1.0.0_x64.msix
```

The local deploy script builds, signs with the shared CmdPal certificate,
reinstalls, and relaunches Command Palette in one step:

```powershell
.\scripts\dev-deploy.ps1
```

## Usage

After installation, open **PowerToys Command Palette** and look for the
**Untappd** provider.

- Type a beer name into **Search Beers** to find beers; Enter opens the beer on
  Untappd, and the context menu copies the name or URL.
- Add a venue from an Untappd venue URL such as
  `https://untappd.com/v/demo-account/4871493`, then poll its feed to populate
  activity and availability.
- Add a user from their RSS URL (`https://untappd.com/rss/user/{username}`).
- Use **Remove Tracking** to stop monitoring something while keeping its
  history; use **Reset Local Collection** (Diagnostics) to wipe everything.

## Project structure

```text
UntappdCommandPalette/
├─ Commands/      # Poll, remove-tracking, open-URL invokable commands
├─ Data/          # SQLite store (UntappdDb) and repository
├─ Pages/         # Command Palette list pages and forms
├─ Services/      # Beer search, RSS parsing, sync, URL/text helpers
├─ Assets/        # App and extension icons
└─ build-msix.ps1 # Signed MSIX build script
```

The provider in `UntappdCommandPaletteCommandsProvider.cs` declares the
top-level commands.

## Documentation

- [CONTEXT.md](CONTEXT.md) — domain language and settled semantics
- [docs/adr/0001-local-sqlite-authoritative-store.md](docs/adr/0001-local-sqlite-authoritative-store.md)
  — why local SQLite is authoritative
- [docs/implementation-plan.md](docs/implementation-plan.md) — original plan
- [docs/development.md](docs/development.md) — build, sign, deploy

## Notes

- `Package.appxmanifest` declares the `internetClient` capability — required for
  search scraping and RSS polling.
- Beer label and photo images are referenced by URL; the extension stores remote
  photo URLs but does not download or cache image files.

## Privacy

No analytics, no telemetry. The extension only talks to `untappd.com` to perform
searches and poll the RSS feeds you add.

## License

MIT — see [LICENSE](LICENSE).

## Disclaimer

Independent extension for Microsoft PowerToys; not affiliated with or endorsed by
Microsoft or Untappd.
