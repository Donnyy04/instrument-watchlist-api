using System.Collections.Concurrent;
using Watchlist.Api.Models;

namespace Watchlist.Api.Services;

// Thread-safe in-memory storage. Data is lost when the application restarts.
public sealed class InMemoryWatchlistRepository : IWatchlistRepository
{
    // Key = symbol. OrdinalIgnoreCase makes "msft" and "MSFT" the same key.
    private readonly ConcurrentDictionary<string, WatchlistItem> _items =
        new(StringComparer.OrdinalIgnoreCase);

    public bool TryAdd(WatchlistItem item) =>
        _items.TryAdd(item.Symbol, item);

    public IReadOnlyList<WatchlistItem> GetAll() =>
        _items.Values
            .OrderBy(item => item.Symbol, StringComparer.Ordinal)
            .ToList();
}