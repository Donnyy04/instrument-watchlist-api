using Watchlist.Api.Models;
using Watchlist.Api.Services;
using Xunit;

namespace Watchlist.Tests;

public class InMemoryWatchlistRepositoryTests
{
    [Fact]
    public void GetAll_ReturnsEmptyList_WhenNoItems()
    {
        var repository = new InMemoryWatchlistRepository();

        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void TryAdd_RejectsDuplicateSymbol_RegardlessOfCasing()
    {
        var repository = new InMemoryWatchlistRepository();

        Assert.True(repository.TryAdd(new WatchlistItem("MSFT", 120m, null)));
        Assert.False(repository.TryAdd(new WatchlistItem("msft", 100m, null)));

        var saved = Assert.Single(repository.GetAll());
        Assert.Equal(120m, saved.TargetPrice); // the original item was kept
    }

    [Fact]
    public void GetAll_ReturnsItemsSortedBySymbol()
    {
        var repository = new InMemoryWatchlistRepository();
        repository.TryAdd(new WatchlistItem("NVDA", 70m, null));
        repository.TryAdd(new WatchlistItem("AAPL", 80m, null));
        repository.TryAdd(new WatchlistItem("MSFT", 120m, null));

        var symbols = repository.GetAll().Select(item => item.Symbol);

        Assert.Equal(["AAPL", "MSFT", "NVDA"], symbols);
    }
}