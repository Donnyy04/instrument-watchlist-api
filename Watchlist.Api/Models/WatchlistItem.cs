namespace Watchlist.Api.Models;

// A saved watchlist entry. Symbol is always stored in uppercase.
public sealed record WatchlistItem(string Symbol, decimal TargetPrice, string? Note);