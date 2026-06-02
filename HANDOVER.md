# Untappd Command Palette handover

## Current status

The project is a standalone PowerToys Command Palette extension backed by a local SQLite database. It no longer depends on the pi Untappd webserver/API. The implementation currently builds and packages as an MSIX.

Latest committed state:

```text
7a4892d Add feed health and tracking lifecycle actions
```

Working tree was clean when this handover was written.

## Important docs

- `CONTEXT.md` — domain language and settled semantics.
- `docs/adr/0001-local-sqlite-authoritative-store.md` — decision to use local SQLite as authoritative storage.
- `docs/implementation-plan.md` — original implementation plan.
- `docs/development.md` — build/deploy commands.

## Build/deploy

Debug build:

```powershell
dotnet build .\UntappdCommandPalette.sln -c Debug
```

Build MSIX:

```powershell
.\UntappdCommandPalette\build-msix.ps1 -Version 0.1.0 -Platforms x64
```

Local deploy:

```powershell
.\scripts\dev-deploy.ps1
```

This uses the shared CmdPal signing certificate via `scripts/sign-local.ps1` and 1Password.

## Implemented capabilities

### Project/package

- .NET 9 Windows Command Palette/MSIX project scaffolded.
- Builds against the `Microsoft.CommandPalette.Extensions` NuGet package (0.9.260303001) with **no vendored SDK**. The committed `tools/cmdpal-sdk` DLL/winmd and the `build-msix.ps1` override step were removed.
- ROOT CAUSE of the old "extension shows up but has no commands" problem: the package must ship `Microsoft.CommandPalette.Extensions.winmd` — the CmdPal host builds the cross-process proxy for `IExtension` from that interface metadata. Without it, activation fails with `E_NOINTERFACE` (0x80004002, logged as "Failed to find ... -2147467262" + "You forgot to start the extension"). The old vendoring override happened to copy the winmd into the package as a side effect, which is why it "worked". It was never about the SDK version or WinRT IIDs — the IIDs in NuGet 0.9.260303001, the old vendored 0.9.260326002, and NuGet 0.11 all match the current host (verified via the GuidAttribute IIDs in the winmds).
- The winmd is now forced into the publish output via the `IncludeCmdPalSdkWinmdInPublish` target in the csproj (the SDK package marks the winmd `CopyToOutputDirectory` but not `CopyToPublishDirectory`, so `dotnet publish` otherwise drops it).
- Stayed on net9 + NuGet 0.9 + CsWinRT 2.2.0 (the proven toolchain). The only newer NuGet (0.11.260520004) targets .NET 10, which currently needs preview-only CsWinRT (2.3.0-prerelease / 3.0-preview) — not worth it for a shipping extension. Revisit when CmdPal publishes a net9-targeted newer SDK or CsWinRT 2.3.0+ goes stable.
- Untappd icon applied to packaged assets.

### Local SQLite storage

Database path:

```text
%LOCALAPPDATA%\UntappdCommandPalette\untappd.db
```

Data layer:

- `UntappdCommandPalette/Data/UntappdDb.cs`
- `UntappdCommandPalette/Data/UntappdRepository.cs`

Current tables:

- `schema_migrations`
- `tracked_venues`
- `tracked_users`
- `tracked_rss_feeds`
- `known_breweries`
- `known_beers`
- `activity_events`
- `available_beers`
- `venue_aliases`

### Parsing/sync

Services:

- `Services/UntappdUrlParser.cs`
- `Services/UntappdRssParser.cs`
- `Services/TextNormalizer.cs`
- `Services/UntappdSyncService.cs`

Current behavior:

- Venue URL parsing supports `https://untappd.com/v/{slug}/{id}`.
- Venue RSS is derived as `https://untappd.com/rss/venue/{id}`.
- User RSS parsing supports `/rss/user/{username}`.
- RSS URL allowlist only permits HTTPS `untappd.com/rss/...`.
- RSS title parsing is right-to-left:
  - last ` at ` -> venue
  - last ` by ` -> brewery
  - remaining text after `is drinking a/an` -> beer
- Parses check-in ID from link/guid `/checkin/{id}`.
- Parses optional rating/comment/photo URL from RSS description.
- Polling records attempt/success/failure state per feed.
- Imported RSS creates/updates:
  - Known Brewery
  - Known Beer
  - Activity Event
  - Available Beer when venue is resolved

### Command Palette pages

Top-level commands currently registered in `UntappdCommandPaletteCommandsProvider.cs`:

- `Tracked Venues`
- `Tracked Users`
- `Known Beers`
- `Recent Activity`
- `RSS Feeds`
- `Diagnostics`

Pages/forms:

- `Pages/VenuesPage.cs`
- `Pages/VenueAvailableBeersPage.cs`
- `Pages/UsersPage.cs`
- `Pages/BeersPage.cs`
- `Pages/ActivityPage.cs`
- `Pages/RssFeedsPage.cs`
- `Pages/DiagnosticsPage.cs`
- `Pages/AddVenueFormContent.cs`
- `Pages/AddUserFormContent.cs`
- `Pages/ResetCollectionFormContent.cs`
- `Pages/FormPage.cs`

Commands:

- `Commands/PollFeedCommand.cs`
- `Commands/PollDueFeedsCommand.cs`
- `Commands/RemoveTrackingCommand.cs`
- `Commands/OpenExternalUrlCommand.cs`

### User flows available now

1. Add a tracked venue from an Untappd venue URL.
2. Add a tracked user from an Untappd user RSS URL.
3. Poll individual feeds.
4. Poll all due feeds.
5. View feed health in RSS Feeds.
6. View recent activity.
7. View known beers.
8. Open a venue and view available beers with freshness buckets.
9. Remove Tracking for venues/users while preserving history.
10. Reset Local Collection from Diagnostics with `RESET` confirmation.

## Test data used

Venue RSS:

```text
https://untappd.com/rss/venue/4871493
```

User RSS shape tested manually with:

```text
https://untappd.com/rss/user/nickknissen?key=...
```

Do not commit private user RSS keys.

## Domain decisions to preserve

See `CONTEXT.md` for full wording. Key decisions:

- Local SQLite is the authoritative **Local Collection**, not a cache.
- **Tracked Venue** and **Tracked User** are explicit only.
- **Known Beer** and **Known Brewery** can be discovered from RSS.
- RSS check-ins can create **Available Beer** when linked to a tracked venue.
- `Untappd at Home` is a **Home Check-in Location**, not a shared venue.
- Availability confidence is computed on read with freshness buckets:
  - Fresh <= 2 days
  - Likely 3–7 days
  - Stale 8–14 days
  - Old 15+ days
- Old available beers remain visible.
- Remove Tracking stops future tracking but preserves history.
- Reset Local Collection is destructive and distinct from Remove Tracking.

## Known gaps / next recommended slice

Recommended next slice: **manual venue aliasing + unmatched activity review**.

Why: user RSS often only gives a venue name, not a venue ID. Current code can only auto-match if normalized venue name equals a tracked venue's normalized name. If names differ, the event remains unlinked and availability is not created.

Suggested implementation:

1. Add repository query for unmatched activity:
   - `venue_name IS NOT NULL`
   - `venue_id IS NULL`
   - venue name is not `Untappd at Home`
2. Add `Unmatched Activity` page.
3. Add form/action to link an RSS venue name to a Tracked Venue.
4. Create `venue_aliases` row.
5. Backfill matching historical events:
   - set `venue_id`
   - create/update `available_beers` with source `activity-alias`
6. Add alias list/remove UI later, likely under Diagnostics or a dedicated Venue Aliases page.

## Other follow-up ideas

- Improve raw payload storage. Current `activity_events.raw_payload` stores `checkin.RawTitle`, not full raw XML/item JSON. This was done to avoid trim/AOT warnings from `JsonSerializer.Serialize`. Better options:
  - store selected RSS fields manually as a small JSON string
  - add source-generated JSON context
  - add a separate text payload builder
- Add details panes for activity/beer/venue rows.
- Add edit forms for tracked venues/users/feed interval.
- Add manual availability source (`manual`) UI.
- Add venue alias management page.
- Add tests for `UntappdRssParser.ParseTitle` edge cases.
- Add migration v2 if schema needs changing; current migration framework is minimal.
- Check whether `datetime(last_poll_attempt_at)` correctly handles the stored `O` timestamps in SQLite due checks. If not, compare using parsed timestamps in C# instead.
- Consider formatting dates as relative times in UI.
- Replace duplicated long SQL methods with smaller repository classes if the file grows further.

## Files most likely to change next

- `UntappdCommandPalette/Data/UntappdRepository.cs`
- `UntappdCommandPalette/Pages/ActivityPage.cs`
- new `Pages/UnmatchedActivityPage.cs`
- new alias form content page
- possibly `CONTEXT.md` if alias behavior is refined

## Validation checklist before next commit

Run:

```powershell
dotnet build .\UntappdCommandPalette.sln -c Debug
.\UntappdCommandPalette\build-msix.ps1 -Version 0.1.0 -Platforms x64
```

Then optionally:

```powershell
.\scripts\dev-deploy.ps1
```

Manual smoke test:

1. Add venue `https://untappd.com/v/demo-account/4871493`.
2. Poll its feed.
3. Confirm Recent Activity, Known Beers, and venue Available Beers populate.
4. Add a user RSS feed.
5. Poll user feed.
6. Confirm `Untappd at Home` entries show in Activity but do not create venue availability.
7. Try Remove Tracking and Reset Local Collection.
