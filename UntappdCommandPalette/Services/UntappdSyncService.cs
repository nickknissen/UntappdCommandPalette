using System;
using System.Net.Http;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Services;

internal sealed class UntappdSyncService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    private readonly UntappdRepository _repository;

    public UntappdSyncService(UntappdRepository repository)
    {
        _repository = repository;
    }

    public PollResult PollFeed(long feedId)
    {
        var feed = _repository.GetRssFeed(feedId);
        if (feed is null) return new PollResult(false, "Feed not found.", 0, 0);
        return PollFeed(feed);
    }

    public PollResult PollDueFeeds(string? ownerType = null)
    {
        var feeds = _repository.ListDueRssFeeds(ownerType);
        var processed = 0;
        var imported = 0;
        var failures = 0;
        foreach (var feed in feeds)
        {
            var result = PollFeed(feed);
            processed += result.ItemsProcessed;
            imported += result.NewEvents;
            if (!result.Ok) failures++;
        }

        return failures == 0
            ? new PollResult(true, $"Polled {feeds.Count} feed(s); imported {imported} new event(s).", processed, imported)
            : new PollResult(false, $"Polled {feeds.Count} feed(s) with {failures} failure(s); imported {imported} new event(s).", processed, imported);
    }

    private PollResult PollFeed(RssFeedRecord feed)
    {
        _repository.RecordPollAttempt(feed.Id);

        if (!UntappdUrlParser.IsAllowedRssUrl(feed.RssUrl))
        {
            const string message = "RSS URL is not an allowed Untappd HTTPS RSS URL.";
            _repository.RecordPollFailure(feed.Id, message);
            return new PollResult(false, message, 0, 0);
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, feed.RssUrl);
            request.Headers.UserAgent.ParseAdd("UntappdCommandPalette/0.1.0");
            var response = Http.Send(request);
            response.EnsureSuccessStatusCode();
            var xml = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

            var sourceVenueId = string.Equals(feed.OwnerType, "venue", StringComparison.OrdinalIgnoreCase) ? (int?)checked((int)feed.OwnerId) : null;
            var checkins = UntappdRssParser.ParseFeed(xml, feed.OwnerType, sourceVenueId);
            var imported = 0;
            foreach (var checkin in checkins)
            {
                if (_repository.ImportParsedCheckin(feed, checkin)) imported++;
            }

            _repository.RecordPollSuccess(feed.Id);
            return new PollResult(true, $"Imported {imported} new event(s) from {checkins.Count} item(s).", checkins.Count, imported);
        }
        catch (Exception ex)
        {
            _repository.RecordPollFailure(feed.Id, ex.Message);
            return new PollResult(false, ex.Message, 0, 0);
        }
    }
}

internal sealed record PollResult(bool Ok, string Message, int ItemsProcessed, int NewEvents);
