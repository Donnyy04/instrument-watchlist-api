using System.ComponentModel.DataAnnotations;
using Watchlist.Api.Validation;

namespace Watchlist.Api.Contracts;

// The JSON body accepted by POST /watchlist-items.
public sealed class CreateWatchlistItemRequest
{
    [Required(ErrorMessage = "Symbol is required.")]
    [MaxLength(10, ErrorMessage = "Symbol must be at most 10 characters.")]
    public string? Symbol { get; init; }

    [Required(ErrorMessage = "TargetPrice is required.")]
    [GreaterThanZero]
    public decimal? TargetPrice { get; init; }

    [MaxLength(250, ErrorMessage = "Note must be at most 250 characters.")]
    public string? Note { get; init; }
}