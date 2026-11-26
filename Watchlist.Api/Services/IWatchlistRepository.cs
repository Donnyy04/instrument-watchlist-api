using Watchlist.Api.Models;

namespace Watchlist.Api.Services;


public interface IWatchlistRepository
{
    // Adds the item. Returns false if an item with the same symbol already exists.
    bool TryAdd(WatchlistItem item);

    // Returns a snapshot of all saved items, ordered by symbol.
    IReadOnlyList<WatchlistItem> GetAll();
}