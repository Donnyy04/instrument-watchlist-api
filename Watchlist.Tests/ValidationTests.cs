using System.ComponentModel.DataAnnotations;
using Watchlist.Api.Contracts;
using Watchlist.Api.Validation;
using Xunit;

namespace Watchlist.Tests;

public class ValidationTests
{
    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        var request = new CreateWatchlistItemRequest { Symbol = "MSFT", TargetPrice = 120m, Note = "ok" };

        Assert.Empty(Validate(request));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ABCDEFGHIJK")] // 11 characters
    public void InvalidSymbol_IsRejected(string? symbol)
    {
        var request = new CreateWatchlistItemRequest { Symbol = symbol, TargetPrice = 120m };

        Assert.Contains(Validate(request), r => r.MemberNames.Contains("Symbol"));
    }

    [Fact]
    public void MissingTargetPrice_IsRejected()
    {
        var request = new CreateWatchlistItemRequest { Symbol = "MSFT" };

        Assert.Contains(Validate(request), r => r.MemberNames.Contains("TargetPrice"));
    }

    [Fact]
    public void NoteLongerThan250Characters_IsRejected()
    {
        var request = new CreateWatchlistItemRequest
        {
            Symbol = "MSFT",
            TargetPrice = 120m,
            Note = new string('N', 251),
        };

        Assert.Contains(Validate(request), r => r.MemberNames.Contains("Note"));
    }

    [Fact]
    public void GreaterThanZero_RejectsZeroAndNegative()
    {
        var attribute = new GreaterThanZeroAttribute();

        Assert.False(attribute.IsValid(0m));
        Assert.False(attribute.IsValid(-5m));
    }

    [Fact]
    public void GreaterThanZero_AcceptsSmallPositiveValueAndNull()
    {
        var attribute = new GreaterThanZeroAttribute();

        Assert.True(attribute.IsValid(0.001m));
        Assert.True(attribute.IsValid(null)); // "missing" is [Required]'s job
    }

    // Runs the same data-annotation validation that [ApiController] runs for real requests.
    private static List<ValidationResult> Validate(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }
}