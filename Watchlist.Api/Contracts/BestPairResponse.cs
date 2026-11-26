using Watchlist.Api.Models;

namespace Watchlist.Api.Contracts;

// The JSON returned by GET /watchlist-items/best-pair.
public sealed record BestPairResponse(
    IReadOnlyList<WatchlistItem> Items,
    decimal? CombinedTargetPrice,
    string? Message)
{
    public const string NoMatchMessage = "No matching pair";

    public static BestPairResponse From(ItemPair pair) =>
        new([pair.First, pair.Second], pair.CombinedTargetPrice, Message: null);

    public static BestPairResponse NoMatch() =>
        new([], CombinedTargetPrice: null, NoMatchMessage);
}