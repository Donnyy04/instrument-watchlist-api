using Microsoft.AspNetCore.Mvc;
using Watchlist.Api.Contracts;
using Watchlist.Api.Models;
using Watchlist.Api.Services;
using System.ComponentModel.DataAnnotations;
using Watchlist.Api.Validation;

namespace Watchlist.Api.Controllers;

[ApiController]
[Route("watchlist-items")]
public sealed class WatchlistItemsController : ControllerBase
{
    private readonly IWatchlistRepository _repository;

    public WatchlistItemsController(IWatchlistRepository repository)
    {
        _repository = repository;
    }
    // Adds an item to the watchlist.
    [HttpPost]
    [ProducesResponseType<WatchlistItem>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public IActionResult Create(CreateWatchlistItemRequest request)
    {
        // [ApiController] has already validated the request at this point,
        // so Symbol and TargetPrice are guaranteed to have values.
        var item = new WatchlistItem(
            Symbol: request.Symbol!.Trim().ToUpperInvariant(),
            TargetPrice: request.TargetPrice!.Value,
            Note: string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim());

        if (!_repository.TryAdd(item))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Duplicate symbol",
                detail: $"Symbol '{item.Symbol}' is already in the watchlist.");
        }

        return StatusCode(StatusCodes.Status201Created, item);
    }

    // Returns every saved item, or an empty list when none exist.
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WatchlistItem>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<WatchlistItem>> GetAll() =>
        Ok(_repository.GetAll());

    // Returns the two different items whose combined target price is closest to,
    // without exceeding, targetTotal.

    [HttpGet("best-pair")]
    [ProducesResponseType<BestPairResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<BestPairResponse> GetBestPair(
        [FromQuery, Required(ErrorMessage = "targetTotal is required."), GreaterThanZero]
        decimal? targetTotal)
    {
        var pair = BestPairFinder.Find(_repository.GetAll(), targetTotal!.Value);

        return Ok(pair is null ? BestPairResponse.NoMatch() : BestPairResponse.From(pair));
    }
}