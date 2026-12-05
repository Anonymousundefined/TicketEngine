using System.Collections.Concurrent;

namespace TicketEngine.Infrastructure.Services;

public sealed class SeatPresenceService
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(25);

    private sealed record PresenceEntry(DateTime ExpiresAtUtc);

    // Key: "{eventId}:{seatId}:{sessionId}"
    private readonly ConcurrentDictionary<string, PresenceEntry> _entries = new();

    public void Touch(Guid eventId, Guid seatId, string sessionId)
    {
        PruneExpired();
        var key = $"{eventId:N}:{seatId:N}:{sessionId}";
        _entries[key] = new PresenceEntry(DateTime.UtcNow.Add(Ttl));
    }

    public void ClearSessionSeat(Guid eventId, Guid seatId, string sessionId)
    {
        var key = $"{eventId:N}:{seatId:N}:{sessionId}";
        _entries.TryRemove(key, out _);
    }

    public Dictionary<Guid, int> GetCountsForEvent(Guid eventId)
    {
        PruneExpired();
        var prefix = $"{eventId:N}:";
        var counts = new Dictionary<Guid, int>();

        foreach (var kvp in _entries)
        {
            if (!kvp.Key.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            var parts = kvp.Key.Split(':');
            if (parts.Length >= 2 && Guid.TryParseExact(parts[1], "N", out var seatId))
            {
                counts[seatId] = counts.GetValueOrDefault(seatId) + 1;
            }
        }

        return counts;
    }

    private void PruneExpired()
    {
        var now = DateTime.UtcNow;
        foreach (var kvp in _entries)
        {
            if (kvp.Value.ExpiresAtUtc <= now)
            {
                _entries.TryRemove(kvp.Key, out _);
            }
        }
    }
}
