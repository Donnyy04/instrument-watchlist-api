namespace Watchlist.Api.Models;

// Two different watchlist items. First.Symbol is always alphabetically before Second.Symbol.
public sealed record ItemPair(WatchlistItem First, WatchlistItem Second)
{
    public decimal CombinedTargetPrice => First.TargetPrice + Second.TargetPrice;
}