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
SELECT v.id, v.untappd_venue_id, v.slug, v.name, v.url, f.rss_url, f.last_poll_attempt_at, f.last_poll_success_at, f.last_error, f.consecutive_failures
FROM tracked_venues v
LEFT JOIN tracked_rss_feeds f ON f.owner_type = 'venue' AND f.owner_id = v.id AND f.enabled = 1
WHERE v.removed_at IS NULL
ORDER BY v.name COLLATE NOCASE;
""";
        using var reader = command.ExecuteReader();
        var venues = new List<TrackedVenue>();
        while (reader.Read())
        {
            venues.Add(new TrackedVenue(
                reader.GetInt64(0),
                ReadString(reader, 1),
                ReadString(reader, 2),
                reader.GetString(3),
                reader.GetString(4),
                ReadString(reader, 5),
                ReadString(reader, 6),
                ReadString(reader, 7),
                ReadString(reader, 8),
                reader.IsDBNull(9) ? 0 : reader.GetInt32(9)));
        }
        return venues;
    }

    public AddVenueResult AddTrackedVenue(string url, string? displayName)
    {
        var parsed = UntappdUrlParser.ParseVenueUrl(url);
        if (parsed.VenueId is null)
        {
            return AddVenueResult.Error("Enter a valid Untappd venue URL like https://untappd.com/v/name/123456.");
        }

        var name = string.IsNullOrWhiteSpace(displayName)
            ? HumanizeSlug(parsed.Slug ?? parsed.VenueId)
            : displayName.Trim();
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
""",
                    ("$untappdVenueId", parsed.VenueId),
                    ("$slug", parsed.Slug),
                    ("$name", name),
                    ("$normalizedName", TextNormalizer.NormalizeName(name)),
                    ("$url", url.Trim()),
                    ("$createdAt", now));
                venueId = LastInsertRowId(connection, transaction);
            }
        }

        Execute(connection, transaction, """
INSERT INTO tracked_rss_feeds (owner_type, owner_id, rss_url, created_at)
VALUES ('venue', $ownerId, $rssUrl, $createdAt)
ON CONFLICT(owner_type, owner_id) DO UPDATE SET rss_url = excluded.rss_url, enabled = 1;
""",
            ("$ownerId", venueId),
            ("$rssUrl", parsed.RssUrl),
            ("$createdAt", now));

        transaction.Commit();
        return AddVenueResult.Success(name);
    }

    public IReadOnlyList<TrackedUser> ListTrackedUsers()
    {
        using var connection = _db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
SELECT u.id, u.username, u.display_name, u.rss_url, f.last_poll_attempt_at, f.last_poll_success_at, f.last_error, f.consecutive_failures
FROM tracked_users u
LEFT JOIN tracked_rss_feeds f ON f.owner_type = 'user' AND f.owner_id = u.id AND f.enabled = 1
WHERE u.removed_at IS NULL
ORDER BY u.username COLLATE NOCASE;
""";
        using var reader = command.ExecuteReader();
        var users = new List<TrackedUser>();
        while (reader.Read())
        {
            users.Add(new TrackedUser(
                reader.GetInt64(0),
                reader.GetString(1),
                ReadString(reader, 2),
                reader.GetString(3),
                ReadString(reader, 4),
                ReadString(reader, 5),
                ReadString(reader, 6),
                reader.IsDBNull(7) ? 0 : reader.GetInt32(7)));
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
        if (parsedUsername is not null && !string.Equals(parsedUsername, chosenUsername, StringComparison.OrdinalIgnoreCase))
        {
            return AddUserResult.Error($"Username conflicts with RSS URL. URL is for '{parsedUsername}'.");
        }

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
                Execute(connection, transaction, "UPDATE tracked_users SET display_name = $displayName, rss_url = $rssUrl, removed_at = NULL WHERE id = $id;",
                    ("$displayName", NullIfEmpty(displayName)), ("$rssUrl", rssUrl.Trim()), ("$id", userId));
            }
            else
            {
                Execute(connection, transaction, """
INSERT INTO tracked_users (username, display_name, rss_url, created_at)
VALUES ($username, $displayName, $rssUrl, $createdAt);
""",
                    ("$username", chosenUsername), ("$displayName", NullIfEmpty(displayName)), ("$rssUrl", rssUrl.Trim()), ("$createdAt", now));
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

    private static string Now() => DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);

    private static string? ReadString(SqliteDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetString(index);

    private static object? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();

    private static string HumanizeSlug(string slug) => string.Join(' ', slug.Replace('-', ' ').Replace('_', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static long LastInsertRowId(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        command.ExecuteNonQuery();
    }
}

internal sealed record TrackedVenue(long Id, string? UntappdVenueId, string? Slug, string Name, string Url, string? RssUrl, string? LastPollAttemptAt, string? LastPollSuccessAt, string? LastError, int ConsecutiveFailures);
internal sealed record TrackedUser(long Id, string Username, string? DisplayName, string RssUrl, string? LastPollAttemptAt, string? LastPollSuccessAt, string? LastError, int ConsecutiveFailures);
internal sealed record AddVenueResult(bool Ok, string Message) { public static AddVenueResult Success(string name) => new(true, $"Tracking venue {name}."); public static AddVenueResult Error(string message) => new(false, message); }
internal sealed record AddUserResult(bool Ok, string Message) { public static AddUserResult Success(string username) => new(true, $"Tracking user {username}."); public static AddUserResult Error(string message) => new(false, message); }
