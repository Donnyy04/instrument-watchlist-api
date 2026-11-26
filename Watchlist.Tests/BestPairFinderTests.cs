using Watchlist.Api.Models;
using Watchlist.Api.Services;
using Xunit;

namespace Watchlist.Tests;

public class BestPairFinderTests
{
    // The example watchlist from the assessment, deliberately NOT in alphabetical order,
    // to prove the result does not depend on the order of the input.
    private static readonly List<WatchlistItem> SpecWatchlist =
    [
        Item("MSFT", 120m),
        Item("AAPL", 80m),
        Item("NVDA", 70m),
        Item("IBM", 30m),
    ];

    public static TheoryData<decimal, string, string, decimal> SpecExamples => new()
    {
        { 200m, "AAPL", "MSFT", 200m },   // exact match
        { 155m, "AAPL", "NVDA", 150m },   // closest match (also ties with IBM + MSFT)
        { 5000m, "AAPL", "MSFT", 200m },  // target larger than every pair
    };

    [Theory]
    [MemberData(nameof(SpecExamples))]
    public void Find_ReturnsExpectedPair_ForSpecExamples(
        decimal targetTotal, string expectedFirst, string expectedSecond, decimal expectedTotal)
    {
        var pair = BestPairFinder.Find(SpecWatchlist, targetTotal);

        Assert.NotNull(pair);
        Assert.Equal(expectedFirst, pair.First.Symbol);
        Assert.Equal(expectedSecond, pair.Second.Symbol);
        Assert.Equal(expectedTotal, pair.CombinedTargetPrice);
    }

    [Fact]
    public void Find_ReturnsNull_WhenEveryPairExceedsTarget()
    {
        // Lowest pair is IBM + NVDA = 100, which exceeds 90.
        var pair = BestPairFinder.Find(SpecWatchlist, 90m);

        Assert.Null(pair);
    }

    [Fact]
    public void Find_BreaksTiesAlphabetically()
    {
        List<WatchlistItem> items =
        [
            Item("DDD", 50m),
            Item("CCC", 50m),
            Item("BBB", 60m),
            Item("AAA", 40m),
        ];

        var pair = BestPairFinder.Find(items, 100m);

        Assert.NotNull(pair);
        Assert.Equal("AAA", pair.First.Symbol);
        Assert.Equal("BBB", pair.Second.Symbol);
        Assert.Equal(100m, pair.CombinedTargetPrice);
    }

    [Fact]
    public void Find_ReturnsNull_WhenNoItems()
    {
        Assert.Null(BestPairFinder.Find([], 100m));
    }

    [Fact]
    public void Find_ReturnsNull_WhenOnlyOneItem()
    {
        // Pairing MSFT with itself would be exactly 100; that must not be allowed.
        Assert.Null(BestPairFinder.Find([Item("MSFT", 50m)], 100m));
    }

    [Fact]
    public void Find_NeverSelectsTheSameItemTwice()
    {
        // AAA + AAA would be exactly 100, but AAA + BBB = 110 exceeds it.
        List<WatchlistItem> items = [Item("AAA", 50m), Item("BBB", 60m)];

        Assert.Null(BestPairFinder.Find(items, 100m));
    }

    [Fact]
    public void Find_DoesNotOverflow_WithVeryLargePrices()
    {
        List<WatchlistItem> items =
        [
            Item("BIG1", decimal.MaxValue),
            Item("BIG2", decimal.MaxValue),
        ];

        // A naive "a + b" would throw OverflowException here.
        var pair = BestPairFinder.Find(items, decimal.MaxValue);

        Assert.Null(pair);
    }

    [Fact]
    public void Find_DoesNotModifyTheWatchlist()
    {
        var items = SpecWatchlist.ToList();
        var before = items.ToList();

        BestPairFinder.Find(items, 155m);

        Assert.Equal(before, items);
    }

    private static WatchlistItem Item(string symbol, decimal targetPrice) =>
        new(symbol, targetPrice, Note: null);
}