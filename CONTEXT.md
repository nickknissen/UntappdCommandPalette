# Untappd Command Palette

Untappd Command Palette exposes locally tracked Untappd venues, users, beers, and activity as Windows Command Palette commands.

## Language

**Local Collection**:
The authoritative set of Untappd tracking data owned by the extension on the user's machine.
_Avoid_: Cache, mirror, server data

**Tracked Venue**:
An Untappd venue explicitly added by the user for monitoring in the Local Collection.
_Avoid_: Discovered venue, RSS venue, any venue mentioned in activity

**Tracked User**:
An Untappd user explicitly added by the user with an RSS feed for activity monitoring.
_Avoid_: Discovered user, placeholder user, username mentioned in activity

**Remove Tracking**:
Stop monitoring a Tracked Venue or Tracked User while preserving historical activity and discovered beers.
_Avoid_: Delete venue, delete user, purge history

**Reset Local Collection**:
A destructive diagnostic action that removes all local Untappd tracking data and history.
_Avoid_: Remove tracking, refresh, clear cache

**Known Brewery**:
A brewery discovered through tracked activity or tracked venue data and saved in the Local Collection, with Untappd IDs stored when known but not required.
_Avoid_: Tracked brewery, venue, brewery page requirement

**Known Beer**:
A beer discovered through tracked activity or tracked venue data and saved in the Local Collection, with Untappd IDs stored when known but not required.
_Avoid_: Tracked beer, favorite beer, explicitly saved beer

**Available Beer**:
A Known Beer believed to be available at a Tracked Venue based on venue menu data or tracked activity at that venue.
_Avoid_: Confirmed menu item, guaranteed on tap

**Availability Confidence**:
A freshness score computed from availability freshness indicating how strongly the Local Collection believes an Available Beer is still available.
_Avoid_: Stock count, certainty, guarantee, persisted background score

**Activity Event**:
A check-in or similar Untappd activity imported from a tracked RSS feed, identified by its Untappd check-in ID when available, with optional rating, comment, and photo metadata.
_Avoid_: Menu update, availability record, source-specific duplicate

**Parsed Check-in**:
A check-in interpreted from Untappd RSS item fields such as title, link, guid, description, and feed context.
_Avoid_: Raw RSS item, confirmed API object

**Home Check-in Location**:
Untappd's "Untappd at Home" label for a user's private home check-in context, not a shared physical venue.
_Avoid_: Tracked Venue, venue named Untappd at Home, shared place

**Venue Alias**:
An RSS venue name manually linked to a Tracked Venue.
_Avoid_: Duplicate venue, automatic venue discovery

**Tracked RSS Feed**:
An Untappd RSS feed monitored for Activity Events for a Tracked User or Tracked Venue.
_Avoid_: Webserver feed, disposable import, arbitrary public activity

**Degraded Tracking**:
A tracked item saved in the Local Collection whose activity feed is missing or currently failing.
_Avoid_: Invalid tracking, failed save, disabled item

**Opportunistic Polling**:
Polling tracked RSS feeds when the extension is active and a relevant page or command is opened.
_Avoid_: Background sync, daemon, scheduled service

**Local-First Rendering**:
Showing saved Local Collection data before attempting network refresh.
_Avoid_: Blocking refresh, network-first page load

## Relationships

- A **Local Collection** is stored on the user's machine as internal app storage and does not depend on a pi webserver.
- Untappd is an external source imported into the **Local Collection**, not the owner of the extension's saved tracking choices.
- The MVP SQLite database is not a public interchange format; export/import can be added later.
- **Reset Local Collection** removes tracked venues, tracked users, feeds, activity, known breweries, known beers, aliases, and availability.
- A **Tracked Venue** belongs to exactly one **Local Collection**.
- **Remove Tracking** for a **Tracked Venue** stops future venue tracking and availability updates but preserves historical **Activity Events** and **Known Beers**.
- A **Tracked User** belongs to exactly one **Local Collection** and has exactly one non-empty **Tracked RSS Feed** URL.
- **Remove Tracking** for a **Tracked User** stops future user feed polling but preserves historical **Activity Events** and **Known Beers**.
- A **Tracked User** username may be derived from an RSS URL shaped like `/rss/user/{username}`.
- A **Tracked Venue** may have exactly one public **Tracked RSS Feed**.
- A **Tracked Venue** created from a URL with a numeric Untappd venue ID derives its RSS URL as `https://untappd.com/rss/venue/{venueId}`.
- A **Tracked RSS Feed** is updated through **Opportunistic Polling** or an explicit poll command.
- A **Tracked RSS Feed** records last poll attempt, last successful poll, last error, and consecutive failures.
- Every poll updates the feed's last poll attempt; only successful polls update last successful poll.
- A **Tracked RSS Feed** URL must be an HTTPS Untappd RSS URL.
- Command Palette pages use **Local-First Rendering** and then trigger refresh actions for due feeds.
- Refresh actions are context-specific by default, with a separate global poll-all-due command.
- A **Tracked Venue** can exist under **Degraded Tracking** when its public RSS feed is missing or failing.
- A **Tracked User** can exist under **Degraded Tracking** when its non-empty RSS feed URL is failing validation or polling.
- **Degraded Tracking** should be explained with the relevant **Tracked RSS Feed** poll failure details when available.
- Poll due checks use last poll attempt to avoid retry storms; freshness displays use last successful poll.
- Activity may mention venues that are not **Tracked Venues**.
- Activity may mention users that are not **Tracked Users**.
- A **Known Brewery** may be discovered from tracked RSS activity or tracked venue data.
- A **Known Beer** may belong to one **Known Brewery**.
- A **Known Beer** may be discovered from tracked RSS activity or tracked venue data.
- RSS-imported **Known Beers** may be identified by normalized beer name and optional **Known Brewery** when Untappd beer IDs are unavailable.
- When brewery is unknown, a **Known Beer** should only merge with an existing brewery-specific beer if the normalized beer name has exactly one match in the Local Collection.
- An **Available Beer** belongs to one **Tracked Venue** and one **Known Beer**.
- An **Available Beer** is a current availability belief, distinct from historical **Activity Events**.
- An **Available Beer** has an **Availability Confidence**.
- A tracked check-in at a **Tracked Venue** can create or refresh an **Available Beer** even without scraped menu data.
- Old sightings reduce **Availability Confidence** rather than deleting the **Available Beer** automatically.
- MVP computes **Availability Confidence** from `last_seen_at` when displaying availability rather than relying on background decay jobs.
- MVP displays **Availability Confidence** as freshness buckets: Fresh within 2 days, Likely for 3–7 days, Stale for 8–14 days, and Old for 15+ days.
- A **Tracked RSS Feed** creates **Activity Events** and **Known Beers**.
- A **Parsed Check-in** may derive beer, brewery, venue, and user names from RSS title text.
- RSS title parsing works from the right: split the last " at " for venue, then the last " by " for brewery, then parse the drinker and beer from the remaining text.
- Venue-feed **Parsed Check-ins** link to the feed's **Tracked Venue** even when the RSS item omits venue IDs.
- A **Home Check-in Location** is scoped to the checking-in user and must not be merged across users as one venue.
- A **Home Check-in Location** does not create or refresh an **Available Beer** for a **Tracked Venue**.
- Activity displays a **Home Check-in Location** as home context with a HOME tag, not as a clickable shared venue.
- A **Venue Alias** belongs to exactly one **Tracked Venue**.
- A **Venue Alias** can link future **Parsed Check-ins** to its **Tracked Venue**.
- Automatic normalized venue matching may link a single **Activity Event**, but does not create a **Venue Alias** without user confirmation.
- An Untappd check-in corresponds to at most one **Activity Event** in the Local Collection, even if seen through multiple **Tracked RSS Feeds**.
- An **Activity Event** may include rating, comment, remote photo URL, and raw RSS payload when available.
- MVP stores remote photo URLs but does not download or cache photo images locally.
- A **Tracked User** RSS feed creates **Activity Events** and **Known Beers** even when the event venue is not a **Tracked Venue**.
- A **Tracked Venue** RSS feed creates **Activity Events**, **Known Beers**, and **Available Beers** for that **Tracked Venue**.
- An **Activity Event** creates or refreshes an **Available Beer** only when it happened at a **Tracked Venue**.
- An automatically matched **Activity Event** can refresh an **Available Beer**, with its source recorded as activity-auto-match.
- Availability is stored separately from activity history so venue pages do not need to replay all **Activity Events**.

## Example dialogue

> **Dev:** "If the extension cannot reach Untappd, do we still show tracked venues and past activity?"
> **Domain expert:** "Yes — those belong to the **Local Collection** and remain available offline."

## Flagged ambiguities

- "Store the data locally in sqlite" could mean either a disposable cache or the product's source of truth; resolved as an authoritative **Local Collection**.
- "Venue" could mean any venue appearing in RSS activity or only venues the user monitors; resolved as **Tracked Venue** for explicit user-added venues.
- Deleting or untracking a venue means **Remove Tracking**, not erase historical activity.
- "User" could mean any username found in activity or only users the user monitors; resolved as **Tracked User** for explicit user-added users with non-empty RSS feed URLs.
- Deleting or untracking a user means **Remove Tracking**, not erase historical activity.
- **Reset Local Collection** is distinct from **Remove Tracking** and should require explicit confirmation.
- "Beer" could mean only explicitly saved beers or all beers discovered through monitoring; resolved as **Known Beer** for discovered beers saved from tracked sources.
- "Available" could mean only confirmed by venue menu or inferred from check-in activity; resolved as **Available Beer** including both menu-confirmed and activity-inferred availability.
- "Available" does not mean guaranteed in stock; **Availability Confidence** captures staleness and uncertainty.
- **Availability Confidence** is display-time freshness for MVP, not an always-updated stored fact.
- Availability lists sort by freshness bucket and then newest sighting first.
- Old **Available Beers** remain visible by default below fresher items with an OLD tag.
- "Tracked activity" means imported **Activity Events** from **Tracked RSS Feeds**, not arbitrary public Untappd activity.
- Duplicate RSS sightings of the same Untappd check-in should resolve to one **Activity Event**.
- Real Untappd RSS samples expose the check-in ID in the item link/guid URL.
- Real Untappd RSS samples may expose ratings, comments, and remote photo URLs in item descriptions.
- Real Untappd RSS samples do not reliably expose beer IDs or venue IDs inside item content; store Untappd IDs when known but do not require them.
- Beer deduplication without Untappd IDs uses normalized names and **Known Brewery** identity, and avoids merging ambiguous same-name beers across breweries.
- RSS title parsing is first-class behavior because real Untappd RSS samples carry beer, brewery, venue, and user names primarily in item titles.
- "by" and "at" may appear inside names; title parsing uses rightmost separators to reduce false splits.
- "Untappd at Home" looks like a venue in RSS titles but is a **Home Check-in Location**, not a shared **Tracked Venue**.
- RSS venue names may differ from tracked venue names; resolved with **Venue Aliases** when automatic normalized matching is insufficient.
- Persistent **Venue Aliases** are user-confirmed, not created by automatic matching.
- Availability created from automatic venue matching should remain distinguishable from venue-feed or alias-confirmed availability.
- Venue RSS is public but still only monitored for explicit **Tracked Venues**.
- A failed RSS discovery or validation does not prevent creating a **Tracked Venue**; it puts the venue in **Degraded Tracking**.
- A **Tracked Venue** URL without a numeric Untappd venue ID can be saved but starts in **Degraded Tracking** without an automatic RSS feed.
- A missing **Tracked User** RSS URL prevents creation, but a failing non-empty RSS URL creates the user under **Degraded Tracking**.
- If a provided **Tracked User** username conflicts with the username parsed from the RSS URL, the extension should warn or block until the identity is resolved.
- MVP polling is not always-on; "polling" means **Opportunistic Polling** unless a future background capability is explicitly added.
- The extension must not fetch arbitrary RSS hosts; RSS polling is limited to Untappd HTTPS RSS URLs.
- Opening a page should not block on network polling; use **Local-First Rendering** and refresh afterward.
- A page refresh should poll feeds relevant to that page; full synchronization is an explicit global action.
