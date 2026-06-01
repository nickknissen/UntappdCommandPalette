# Untappd Command Palette implementation plan

## Goal

Build a standalone PowerToys Command Palette extension for tracking Untappd venues, users, beers, and activity from local SQLite storage. The extension imports Untappd RSS directly and does not depend on the pi Untappd webserver/API.

## MVP scope

1. Scaffold a .NET 9 Command Palette/MSIX project following the existing TablePlus/Home Assistant pattern.
2. Store the authoritative Local Collection in SQLite under `%LOCALAPPDATA%\UntappdCommandPalette\untappd.db`.
3. Support explicit Tracked Venues and Tracked Users.
4. Poll HTTPS Untappd RSS feeds opportunistically or by explicit command.
5. Parse real Untappd RSS titles/links/descriptions into Activity Events, Known Breweries, Known Beers, and Available Beers.
6. Render local data first; refresh is explicit/context-specific.
7. Preserve history when tracking is removed.

## Core schema

- `schema_migrations`
- `tracked_venues`
- `tracked_users`
- `tracked_rss_feeds`
- `known_breweries`
- `known_beers`
- `activity_events`
- `available_beers`
- `venue_aliases`

## Implementation order

1. Scaffold project from TablePlus pattern and ensure it builds.
2. Add `Microsoft.Data.Sqlite` package version and project reference.
3. Add data layer:
   - database path resolution
   - connection factory
   - migrations
   - reset command support
4. Add domain models and repository methods for MVP reads/writes.
5. Add Untappd URL/RSS parsing:
   - venue URL -> venue ID/slug/RSS URL
   - user RSS URL -> username
   - check-in URL/guid -> check-in ID
   - RSS title parsed from the right: last ` at `, then last ` by `
   - rating/comment/photo extraction from description
6. Add sync service:
   - poll one feed
   - poll due feeds by context
   - dedupe by check-in ID
   - update Known Brewery / Known Beer / Activity Event / Available Beer
   - record feed health
7. Add Command Palette pages:
   - Diagnostics
   - Venues
   - Users
   - Recent Activity
   - Venue Available Beers
8. Add commands/forms:
   - Add Tracked Venue
   - Add Tracked User
   - Poll Feed / Poll Due Feeds
   - Remove Tracking
   - Reset Local Collection

## Defaults

- Availability sources: `venue-rss`, `activity-auto-match`, `activity-alias`, `manual`, `menu`.
- Availability confidence is computed on read as freshness buckets: Fresh, Likely, Stale, Old.
- Old availability remains visible by default.
- Photo images are not cached; only remote photo URLs are stored.
- RSS fetch allowlist is HTTPS `untappd.com/rss/...`.
