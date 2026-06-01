using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Data;

internal sealed class UntappdRepository
{
    private readonly UntappdDb _db;

    public UntappdRepository(UntappdDb db)
    {
        _db = db;
        _db.Initialize();
    }

    public IReadOnlyList<TrackedVenue> ListTrackedVenues()
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT v.id, v.untappd_venue_id, v.slug, v.name, v.url, f.id, f.rss_url, f.last_poll_attempt_at, f.last_poll_success_at, f.last_error, f.consecutive_failures
FROM tracked_venues v
LEFT JOIN tracked_rss_feeds f ON f.owner_type = 'venue' AND f.owner_id = v.id AND f.enabled = 1
WHERE v.removed_at IS NULL
ORDER BY v.name COLLATE NOCASE;
""";
        using var reader = command.ExecuteReader();
        var venues = new List<TrackedVenue>();
        while (reader.Read())
        {
            venues.Add(new TrackedVenue(reader.GetInt64(0), ReadString(reader, 1), ReadString(reader, 2), reader.GetString(3), reader.GetString(4), ReadInt64(reader, 5), ReadString(reader, 6), ReadString(reader, 7), ReadString(reader, 8), ReadString(reader, 9), reader.IsDBNull(10) ? 0 : reader.GetInt32(10)));
        }
        return venues;
    }

    public AddVenueResult AddTrackedVenue(string url, string? displayName)
    {
        var parsed = UntappdUrlParser.ParseVenueUrl(url);
        if (parsed.VenueId is null) return AddVenueResult.Error("Enter a valid Untappd venue URL like https://untappd.com/v/name/123456.");

        var name = string.IsNullOrWhiteSpace(displayName) ? HumanizeSlug(parsed.Slug ?? parsed.VenueId) : displayName.Trim();
        var now = Now();

        using var connection = _db.OpenConnection();
        using var transaction = connection.BeginTransaction();
        long venueId;
        using (var existing = connection.CreateCommand())
        {
            existing.Transaction = transaction;
            existing.CommandText = "SELECT id FROM tracked_venues WHERE untappd_venue_id = $venueId;";
            existing.Parameters.AddWithValue("$venueId", parsed.VenueId);
            var found = existing.ExecuteScalar();
            if (found is not null)
            {
                venueId = Convert.ToInt64(found, System.Globalization.CultureInfo.InvariantCulture);
                Execute(connection, transaction, "UPDATE tracked_venues SET removed_at = NULL WHERE id = $id;", ("$id", venueId));
            }
            else
            {
                Execute(connection, transaction, """
INSERT INTO tracked_venues (untappd_venue_id, slug, name, normalized_name, url, created_at)
VALUES ($untappdVenueId, $slug, $name, $normalizedName, $url, $createdAt);
""", ("$untappdVenueId", parsed.VenueId), ("$slug", parsed.Slug), ("$name", name), ("$normalizedName", TextNormalizer.NormalizeName(name)), ("$url", url.Trim()), ("$createdAt", now));
                venueId = LastInsertRowId(connection, transaction);
            }
        }

        Execute(connection, transaction, """
INSERT INTO tracked_rss_feeds (owner_type, owner_id, rss_url, created_at)
VALUES ('venue', $ownerId, $rssUrl, $createdAt)
ON CONFLICT(owner_type, owner_id) DO UPDATE SET rss_url = excluded.rss_url, enabled = 1;
""", ("$ownerId", venueId), ("$rssUrl", parsed.RssUrl), ("$createdAt", now));

        transaction.Commit();
        return AddVenueResult.Success(name);
    }

    public IReadOnlyList<TrackedUser> ListTrackedUsers()
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT u.id, u.username, u.display_name, u.rss_url, f.id, f.last_poll_attempt_at, f.last_poll_success_at, f.last_error, f.consecutive_failures
FROM tracked_users u
LEFT JOIN tracked_rss_feeds f ON f.owner_type = 'user' AND f.owner_id = u.id AND f.enabled = 1
WHERE u.removed_at IS NULL
ORDER BY u.username COLLATE NOCASE;
""";
        using var reader = command.ExecuteReader();
        var users = new List<TrackedUser>();
        while (reader.Read())
        {
            users.Add(new TrackedUser(reader.GetInt64(0), reader.GetString(1), ReadString(reader, 2), reader.GetString(3), ReadInt64(reader, 4), ReadString(reader, 5), ReadString(reader, 6), ReadString(reader, 7), reader.IsDBNull(8) ? 0 : reader.GetInt32(8)));
        }
        return users;
    }

    public AddUserResult AddTrackedUser(string rssUrl, string? username, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(rssUrl)) return AddUserResult.Error("RSS URL is required.");
        if (!UntappdUrlParser.IsAllowedRssUrl(rssUrl)) return AddUserResult.Error("RSS URL must be an https://untappd.com/rss/... URL.");

        var parsedUsername = UntappdUrlParser.ParseUsernameFromUserRssUrl(rssUrl);
        var chosenUsername = string.IsNullOrWhiteSpace(username) ? parsedUsername : username.Trim();
        if (string.IsNullOrWhiteSpace(chosenUsername)) return AddUserResult.Error("Enter a username or a user RSS URL containing /rss/user/{username}.");
        if (parsedUsername is not null && !string.Equals(parsedUsername, chosenUsername, StringComparison.OrdinalIgnoreCase)) return AddUserResult.Error($"Username conflicts with RSS URL. URL is for '{parsedUsername}'.");

        var now = Now();
        using var connection = _db.OpenConnection();
        using var transaction = connection.BeginTransaction();
        long userId;
        using (var existing = connection.CreateCommand())
        {
            existing.Transaction = transaction;
            existing.CommandText = "SELECT id FROM tracked_users WHERE username = $username COLLATE NOCASE;";
            existing.Parameters.AddWithValue("$username", chosenUsername);
            var found = existing.ExecuteScalar();
            if (found is not null)
            {
                userId = Convert.ToInt64(found, System.Globalization.CultureInfo.InvariantCulture);
                Execute(connection, transaction, "UPDATE tracked_users SET display_name = $displayName, rss_url = $rssUrl, removed_at = NULL WHERE id = $id;", ("$displayName", NullIfEmpty(displayName)), ("$rssUrl", rssUrl.Trim()), ("$id", userId));
            }
            else
            {
                Execute(connection, transaction, """
INSERT INTO tracked_users (username, display_name, rss_url, created_at)
VALUES ($username, $displayName, $rssUrl, $createdAt);
""", ("$username", chosenUsername), ("$displayName", NullIfEmpty(displayName)), ("$rssUrl", rssUrl.Trim()), ("$createdAt", now));
                userId = LastInsertRowId(connection, transaction);
            }
        }

        Execute(connection, transaction, """
INSERT INTO tracked_rss_feeds (owner_type, owner_id, rss_url, created_at)
VALUES ('user', $ownerId, $rssUrl, $createdAt)
ON CONFLICT(owner_type, owner_id) DO UPDATE SET rss_url = excluded.rss_url, enabled = 1;
""", ("$ownerId", userId), ("$rssUrl", rssUrl.Trim()), ("$createdAt", now));

        transaction.Commit();
        return AddUserResult.Success(chosenUsername);
    }

    public void RemoveTracking(string targetType, long targetId)
    {
        var now = Now();
        using var connection = _db.OpenConnection();
        using var transaction = connection.BeginTransaction();

        if (string.Equals(targetType, "venue", StringComparison.OrdinalIgnoreCase))
        {
            Execute(connection, transaction, "UPDATE tracked_venues SET removed_at = $removedAt WHERE id = $id;", ("$removedAt", now), ("$id", targetId));
            Execute(connection, transaction, "UPDATE tracked_rss_feeds SET enabled = 0 WHERE owner_type = 'venue' AND owner_id = $id;", ("$id", targetId));
            Execute(connection, transaction, "DELETE FROM available_beers WHERE venue_id = $id;", ("$id", targetId));
            Execute(connection, transaction, "DELETE FROM venue_aliases WHERE venue_id = $id;", ("$id", targetId));
        }
        else if (string.Equals(targetType, "user", StringComparison.OrdinalIgnoreCase))
        {
            Execute(connection, transaction, "UPDATE tracked_users SET removed_at = $removedAt WHERE id = $id;", ("$removedAt", now), ("$id", targetId));
            Execute(connection, transaction, "UPDATE tracked_rss_feeds SET enabled = 0 WHERE owner_type = 'user' AND owner_id = $id;", ("$id", targetId));
        }
        else
        {
            throw new ArgumentException("Unknown tracking target type.", nameof(targetType));
        }

        transaction.Commit();
    }

    public void ResetLocalCollection()
    {
        using var connection = _db.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var table in new[] { "available_beers", "activity_events", "venue_aliases", "tracked_rss_feeds", "known_beers", "known_breweries", "tracked_users", "tracked_venues" })
        {
            Execute(connection, transaction, "DELETE FROM " + table + ";");
        }
        transaction.Commit();
    }

    public RssFeedRecord? GetRssFeed(long id)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, owner_type, owner_id, rss_url, poll_interval_minutes, last_poll_attempt_at FROM tracked_rss_feeds WHERE id = $id AND enabled = 1;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadFeed(reader) : null;
    }

    public IReadOnlyList<RssFeedStatusRow> ListRssFeeds()
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT f.id, f.owner_type, f.owner_id, f.rss_url, f.poll_interval_minutes, f.last_poll_attempt_at, f.last_poll_success_at, f.last_error, f.consecutive_failures, f.enabled,
       COALESCE(v.name, u.display_name, u.username, f.owner_type || ' #' || f.owner_id) AS owner_name
FROM tracked_rss_feeds f
LEFT JOIN tracked_venues v ON f.owner_type = 'venue' AND f.owner_id = v.id
LEFT JOIN tracked_users u ON f.owner_type = 'user' AND f.owner_id = u.id
ORDER BY f.enabled DESC, f.owner_type, owner_name COLLATE NOCASE;
""";
        using var reader = command.ExecuteReader();
        var rows = new List<RssFeedStatusRow>();
        while (reader.Read())
        {
            rows.Add(new RssFeedStatusRow(
                reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2), reader.GetString(3), reader.GetInt32(4),
                ReadString(reader, 5), ReadString(reader, 6), ReadString(reader, 7), reader.GetInt32(8), reader.GetInt32(9) == 1, reader.GetString(10)));
        }
        return rows;
    }

    public IReadOnlyList<RssFeedRecord> ListDueRssFeeds(string? ownerType = null)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT id, owner_type, owner_id, rss_url, poll_interval_minutes, last_poll_attempt_at
FROM tracked_rss_feeds
WHERE enabled = 1
  AND ($ownerType IS NULL OR owner_type = $ownerType)
  AND (last_poll_attempt_at IS NULL OR datetime(last_poll_attempt_at) <= datetime('now', '-' || poll_interval_minutes || ' minutes'))
ORDER BY owner_type, id;
""";
        command.Parameters.AddWithValue("$ownerType", ownerType is null ? DBNull.Value : ownerType);
        using var reader = command.ExecuteReader();
        var feeds = new List<RssFeedRecord>();
        while (reader.Read()) feeds.Add(ReadFeed(reader));
        return feeds;
    }

    public void RecordPollAttempt(long feedId) => ExecuteNonQuery("UPDATE tracked_rss_feeds SET last_poll_attempt_at = $ts WHERE id = $id;", ("$ts", Now()), ("$id", feedId));
    public void RecordPollSuccess(long feedId) => ExecuteNonQuery("UPDATE tracked_rss_feeds SET last_poll_success_at = $ts, last_error = NULL, consecutive_failures = 0 WHERE id = $id;", ("$ts", Now()), ("$id", feedId));
    public void RecordPollFailure(long feedId, string error) => ExecuteNonQuery("UPDATE tracked_rss_feeds SET last_error = $error, consecutive_failures = consecutive_failures + 1 WHERE id = $id;", ("$error", error), ("$id", feedId));

    public bool ImportParsedCheckin(RssFeedRecord feed, ParsedCheckin checkin)
    {
        if (string.IsNullOrWhiteSpace(checkin.CheckinId)) return false;
        using var connection = _db.OpenConnection();
        using var transaction = connection.BeginTransaction();

        if (Scalar<long?>(connection, transaction, "SELECT id FROM activity_events WHERE untappd_checkin_id = $id;", ("$id", checkin.CheckinId)) is not null)
        {
            transaction.Commit();
            return false;
        }

        var breweryId = string.IsNullOrWhiteSpace(checkin.BreweryName) ? null : GetOrCreateBrewery(connection, transaction, checkin.BreweryName!);
        var beerId = GetOrCreateBeer(connection, transaction, checkin.BeerName, breweryId);
        var (venueId, availabilitySource) = ResolveVenue(connection, transaction, feed, checkin);
        var userId = string.Equals(feed.OwnerType, "user", StringComparison.OrdinalIgnoreCase) ? feed.OwnerId : ResolveUser(connection, transaction, checkin.DisplayUsername);
        var now = Now();

        Execute(connection, transaction, """
INSERT INTO activity_events (untappd_checkin_id, rss_feed_id, source_type, user_id, display_username, venue_id, venue_name, beer_id, beer_name, brewery_id, brewery_name, rating, comment, photo_url, checkin_url, raw_payload, occurred_at, created_at)
VALUES ($checkinId, $feedId, $sourceType, $userId, $displayUsername, $venueId, $venueName, $beerId, $beerName, $breweryId, $breweryName, $rating, $comment, $photoUrl, $checkinUrl, $rawPayload, $occurredAt, $createdAt);
""", ("$checkinId", checkin.CheckinId), ("$feedId", feed.Id), ("$sourceType", feed.OwnerType), ("$userId", userId), ("$displayUsername", checkin.DisplayUsername), ("$venueId", venueId), ("$venueName", checkin.VenueName), ("$beerId", beerId), ("$beerName", checkin.BeerName), ("$breweryId", breweryId), ("$breweryName", checkin.BreweryName), ("$rating", checkin.Rating), ("$comment", checkin.Comment), ("$photoUrl", checkin.PhotoUrl), ("$checkinUrl", checkin.CheckinUrl), ("$rawPayload", checkin.RawTitle), ("$occurredAt", checkin.OccurredAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture)), ("$createdAt", now));
        var eventId = LastInsertRowId(connection, transaction);

        if (venueId is not null && availabilitySource is not null)
        {
            Execute(connection, transaction, """
INSERT INTO available_beers (venue_id, beer_id, last_seen_at, source, last_activity_event_id, created_at, updated_at)
VALUES ($venueId, $beerId, $lastSeenAt, $source, $eventId, $createdAt, $updatedAt)
ON CONFLICT(venue_id, beer_id) DO UPDATE SET last_seen_at = excluded.last_seen_at, source = excluded.source, last_activity_event_id = excluded.last_activity_event_id, updated_at = excluded.updated_at;
""", ("$venueId", venueId), ("$beerId", beerId), ("$lastSeenAt", checkin.OccurredAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture)), ("$source", availabilitySource), ("$eventId", eventId), ("$createdAt", now), ("$updatedAt", now));
        }

        transaction.Commit();
        return true;
    }

    public IReadOnlyList<ActivityEventRow> ListActivityEvents(int limit = 50)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT display_username, beer_name, brewery_name, venue_name, rating, occurred_at, comment
FROM activity_events
ORDER BY occurred_at DESC
LIMIT $limit;
""";
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var rows = new List<ActivityEventRow>();
        while (reader.Read()) rows.Add(new ActivityEventRow(ReadString(reader, 0), reader.GetString(1), ReadString(reader, 2), ReadString(reader, 3), reader.IsDBNull(4) ? null : reader.GetDouble(4), reader.GetString(5), ReadString(reader, 6)));
        return rows;
    }

    public IReadOnlyList<AvailableBeerRow> ListAvailableBeers(long venueId)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT b.name, br.name, ab.last_seen_at, ab.source, ae.display_username
FROM available_beers ab
JOIN known_beers b ON b.id = ab.beer_id
LEFT JOIN known_breweries br ON br.id = b.brewery_id
LEFT JOIN activity_events ae ON ae.id = ab.last_activity_event_id
WHERE ab.venue_id = $venueId
ORDER BY datetime(ab.last_seen_at) DESC, b.name COLLATE NOCASE;
""";
        command.Parameters.AddWithValue("$venueId", venueId);
        using var reader = command.ExecuteReader();
        var rows = new List<AvailableBeerRow>();
        while (reader.Read()) rows.Add(new AvailableBeerRow(reader.GetString(0), ReadString(reader, 1), reader.GetString(2), reader.GetString(3), ReadString(reader, 4)));
        return rows;
    }

    public IReadOnlyList<KnownBeerRow> ListKnownBeers(int limit = 200)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT b.name, br.name, COUNT(ae.id) AS checkins, MAX(ae.occurred_at) AS last_seen
FROM known_beers b
LEFT JOIN known_breweries br ON br.id = b.brewery_id
LEFT JOIN activity_events ae ON ae.beer_id = b.id
GROUP BY b.id, b.name, br.name
ORDER BY b.name COLLATE NOCASE
LIMIT $limit;
""";
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var rows = new List<KnownBeerRow>();
        while (reader.Read()) rows.Add(new KnownBeerRow(reader.GetString(0), ReadString(reader, 1), reader.GetInt32(2), ReadString(reader, 3)));
        return rows;
    }

    private static RssFeedRecord ReadFeed(SqliteDataReader reader) => new(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2), reader.GetString(3), reader.GetInt32(4), ReadString(reader, 5));

    private static long? GetOrCreateBrewery(SqliteConnection connection, SqliteTransaction transaction, string name)
    {
        var normalized = TextNormalizer.NormalizeName(name);
        var existing = Scalar<long?>(connection, transaction, "SELECT id FROM known_breweries WHERE normalized_name = $normalized;", ("$normalized", normalized));
        if (existing is not null) return existing;
        Execute(connection, transaction, "INSERT INTO known_breweries (name, normalized_name, created_at) VALUES ($name, $normalized, $createdAt);", ("$name", name.Trim()), ("$normalized", normalized), ("$createdAt", Now()));
        return LastInsertRowId(connection, transaction);
    }

    private static long GetOrCreateBeer(SqliteConnection connection, SqliteTransaction transaction, string name, long? breweryId)
    {
        var normalized = TextNormalizer.NormalizeName(name);
        var existing = breweryId is null
            ? Scalar<long?>(connection, transaction, "SELECT id FROM known_beers WHERE normalized_name = $normalized AND brewery_id IS NULL LIMIT 1;", ("$normalized", normalized))
            : Scalar<long?>(connection, transaction, "SELECT id FROM known_beers WHERE normalized_name = $normalized AND brewery_id = $breweryId;", ("$normalized", normalized), ("$breweryId", breweryId));
        if (existing is not null) return existing.Value;
        Execute(connection, transaction, "INSERT INTO known_beers (name, normalized_name, brewery_id, created_at) VALUES ($name, $normalized, $breweryId, $createdAt);", ("$name", name.Trim()), ("$normalized", normalized), ("$breweryId", breweryId), ("$createdAt", Now()));
        return LastInsertRowId(connection, transaction);
    }

    private static (long? VenueId, string? AvailabilitySource) ResolveVenue(SqliteConnection connection, SqliteTransaction transaction, RssFeedRecord feed, ParsedCheckin checkin)
    {
        if (checkin.IsHomeLocation) return (null, null);
        if (string.Equals(feed.OwnerType, "venue", StringComparison.OrdinalIgnoreCase)) return (feed.OwnerId, "venue-rss");
        if (string.IsNullOrWhiteSpace(checkin.VenueName)) return (null, null);

        var normalized = TextNormalizer.NormalizeName(checkin.VenueName!);
        var aliasVenueId = Scalar<long?>(connection, transaction, "SELECT venue_id FROM venue_aliases WHERE normalized_alias = $normalized;", ("$normalized", normalized));
        if (aliasVenueId is not null) return (aliasVenueId, "activity-alias");

        var exactVenueId = Scalar<long?>(connection, transaction, "SELECT id FROM tracked_venues WHERE normalized_name = $normalized AND removed_at IS NULL;", ("$normalized", normalized));
        return exactVenueId is null ? (null, null) : (exactVenueId, "activity-auto-match");
    }

    private static long? ResolveUser(SqliteConnection connection, SqliteTransaction transaction, string displayUsername)
        => Scalar<long?>(connection, transaction, "SELECT id FROM tracked_users WHERE (display_name = $name OR username = $name) AND removed_at IS NULL;", ("$name", displayUsername));

    private static string Now() => DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
    private static string? ReadString(SqliteDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetString(index);
    private static long? ReadInt64(SqliteDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetInt64(index);
    private static object? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    private static string HumanizeSlug(string slug) => string.Join(' ', slug.Replace('-', ' ').Replace('_', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static T? Scalar<T>(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? default : (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }

    private void ExecuteNonQuery(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    private static long LastInsertRowId(SqliteConnection connection, SqliteTransaction transaction) => Scalar<long>(connection, transaction, "SELECT last_insert_rowid();");

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }
}

internal sealed record TrackedVenue(long Id, string? UntappdVenueId, string? Slug, string Name, string Url, long? FeedId, string? RssUrl, string? LastPollAttemptAt, string? LastPollSuccessAt, string? LastError, int ConsecutiveFailures);
internal sealed record TrackedUser(long Id, string Username, string? DisplayName, string RssUrl, long? FeedId, string? LastPollAttemptAt, string? LastPollSuccessAt, string? LastError, int ConsecutiveFailures);
internal sealed record RssFeedRecord(long Id, string OwnerType, long OwnerId, string RssUrl, int PollIntervalMinutes, string? LastPollAttemptAt);
internal sealed record RssFeedStatusRow(long Id, string OwnerType, long OwnerId, string RssUrl, int PollIntervalMinutes, string? LastPollAttemptAt, string? LastPollSuccessAt, string? LastError, int ConsecutiveFailures, bool Enabled, string OwnerName);
internal sealed record ActivityEventRow(string? DisplayUsername, string BeerName, string? BreweryName, string? VenueName, double? Rating, string OccurredAt, string? Comment);
internal sealed record AvailableBeerRow(string BeerName, string? BreweryName, string LastSeenAt, string Source, string? DisplayUsername);
internal sealed record KnownBeerRow(string BeerName, string? BreweryName, int CheckinCount, string? LastSeenAt);
internal sealed record AddVenueResult(bool Ok, string Message) { public static AddVenueResult Success(string name) => new(true, $"Tracking venue {name}."); public static AddVenueResult Error(string message) => new(false, message); }
internal sealed record AddUserResult(bool Ok, string Message) { public static AddUserResult Success(string username) => new(true, $"Tracking user {username}."); public static AddUserResult Error(string message) => new(false, message); }
