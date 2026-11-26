using Watchlist.Api.Models;

namespace Watchlist.Api.Services;

// Finds the pair of different items whose combined target price is as high as possible
// without exceeding the target total. Ties are broken alphabetically.
public static class BestPairFinder
{
    // <returns>The best pair, or null when no pair qualifies (including fewer than two items).</returns>
    public static ItemPair? Find(IReadOnlyList<WatchlistItem> items, decimal targetTotal)
    {
        ItemPair? best = null;

        for (var i = 0; i < items.Count; i++)
        {
            // j starts at i + 1: an item is never paired with itself,
            // and each pair is checked only once (A+B, never again as B+A).
            for (var j = i + 1; j < items.Count; j++)
            {
                var a = items[i];
                var b = items[j];

                // Same as "a + b > targetTotal", written so the addition can never overflow.
                if (a.TargetPrice > targetTotal - b.TargetPrice)
                {
                    continue;
                }

                var candidate = CreateAlphabeticalPair(a, b);

                if (best is null || IsBetter(candidate, best))
                {
                    best = candidate;
                }
            }
        }

        return best;
    }

    private static ItemPair CreateAlphabeticalPair(WatchlistItem a, WatchlistItem b) =>
        string.CompareOrdinal(a.Symbol, b.Symbol) < 0
            ? new ItemPair(a, b)
            : new ItemPair(b, a);

    /// A higher total wins. On equal totals, the alphabetically first pair wins:
    /// compare first symbols, then second symbols.
    private static bool IsBetter(ItemPair candidate, ItemPair current)
    {
        if (candidate.CombinedTargetPrice != current.CombinedTargetPrice)
        {
            return candidate.CombinedTargetPrice > current.CombinedTargetPrice;
        }

        var byFirstSymbol = string.CompareOrdinal(candidate.First.Symbol, current.First.Symbol);
        if (byFirstSymbol != 0)
        {
            return byFirstSymbol < 0;
        }

        return string.CompareOrdinal(candidate.Second.Symbol, current.Second.Symbol) < 0;
    }
}