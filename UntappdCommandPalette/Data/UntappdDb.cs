using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace UntappdCommandPalette.Data;

internal sealed class UntappdDb
{
    private const int CurrentSchemaVersion = 1;

    public string DatabasePath { get; }

    public UntappdDb()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "UntappdCommandPalette");
        Directory.CreateDirectory(dir);
        DatabasePath = Path.Combine(dir, "untappd.db");
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        Execute(connection, transaction, "CREATE TABLE IF NOT EXISTS schema_migrations (version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL);");

        if (GetSchemaVersion(connection, transaction) < CurrentSchemaVersion)
        {
            ApplyV1(connection, transaction);
            Execute(connection, transaction, "INSERT OR IGNORE INTO schema_migrations (version, applied_at) VALUES (1, datetime('now'));");
        }

        transaction.Commit();
    }

    public UntappdDbSummary GetSummary()
    {
        using var connection = OpenConnection();
        return new UntappdDbSummary(
            GetSchemaVersion(connection, null),
            Count(connection, "tracked_venues"),
            Count(connection, "tracked_users"),
            Count(connection, "known_beers"),
            Count(connection, "activity_events"),
            Count(connection, "available_beers"));
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={DatabasePath}");
        connection.Open();
        return connection;
    }

    private static int GetSchemaVersion(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static int Count(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table};";
        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void ApplyV1(SqliteConnection connection, SqliteTransaction transaction)
    {
        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS tracked_venues (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    untappd_venue_id TEXT UNIQUE,
    slug TEXT,
    name TEXT NOT NULL,
    normalized_name TEXT NOT NULL,
    url TEXT NOT NULL,
    created_at TEXT NOT NULL,
    removed_at TEXT
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS tracked_users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT NOT NULL UNIQUE,
    display_name TEXT,
    rss_url TEXT NOT NULL,
    created_at TEXT NOT NULL,
    removed_at TEXT
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS tracked_rss_feeds (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    owner_type TEXT NOT NULL,
    owner_id INTEGER NOT NULL,
    rss_url TEXT NOT NULL,
    poll_interval_minutes INTEGER NOT NULL DEFAULT 15,
    last_poll_attempt_at TEXT,
    last_poll_success_at TEXT,
    last_error TEXT,
    consecutive_failures INTEGER NOT NULL DEFAULT 0,
    enabled INTEGER NOT NULL DEFAULT 1,
    created_at TEXT NOT NULL,
    UNIQUE(owner_type, owner_id)
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS known_breweries (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    untappd_brewery_id TEXT UNIQUE,
    name TEXT NOT NULL,
    normalized_name TEXT NOT NULL UNIQUE,
    created_at TEXT NOT NULL
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS known_beers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    untappd_beer_id TEXT UNIQUE,
    name TEXT NOT NULL,
    normalized_name TEXT NOT NULL,
    brewery_id INTEGER REFERENCES known_breweries(id),
    style TEXT,
    abv REAL,
    ibu REAL,
    created_at TEXT NOT NULL,
    UNIQUE(normalized_name, brewery_id)
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS activity_events (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    untappd_checkin_id TEXT NOT NULL UNIQUE,
    rss_feed_id INTEGER REFERENCES tracked_rss_feeds(id),
    source_type TEXT NOT NULL,
    user_id INTEGER REFERENCES tracked_users(id),
    display_username TEXT,
    venue_id INTEGER REFERENCES tracked_venues(id),
    venue_name TEXT,
    beer_id INTEGER REFERENCES known_beers(id),
    beer_name TEXT NOT NULL,
    brewery_id INTEGER REFERENCES known_breweries(id),
    brewery_name TEXT,
    rating REAL,
    comment TEXT,
    photo_url TEXT,
    checkin_url TEXT,
    raw_payload TEXT NOT NULL,
    occurred_at TEXT NOT NULL,
    created_at TEXT NOT NULL
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS available_beers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    venue_id INTEGER NOT NULL REFERENCES tracked_venues(id),
    beer_id INTEGER NOT NULL REFERENCES known_beers(id),
    last_seen_at TEXT NOT NULL,
    source TEXT NOT NULL,
    last_activity_event_id INTEGER REFERENCES activity_events(id),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    UNIQUE(venue_id, beer_id)
);
""");

        Execute(connection, transaction, """
CREATE TABLE IF NOT EXISTS venue_aliases (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    venue_id INTEGER NOT NULL REFERENCES tracked_venues(id),
    alias TEXT NOT NULL,
    normalized_alias TEXT NOT NULL UNIQUE,
    created_at TEXT NOT NULL
);
""");
    }
}

internal sealed record UntappdDbSummary(
    int SchemaVersion,
    int TrackedVenueCount,
    int TrackedUserCount,
    int KnownBeerCount,
    int ActivityEventCount,
    int AvailableBeerCount);
