# Instrument Watchlist API

A small ASP.NET Core Web API (.NET 10) that stores instruments a user wants to watch and finds the pair of instruments whose combined target price is closest to, without exceeding, a given total.

Data is stored in memory and is lost when the application restarts.

## Requirements

- .NET 10 SDK (the repository includes a `global.json` that selects any .NET 10.0.x SDK)

## Build and run

From the repository root (the folder that contains `InstrumentWatchlist.slnx`):

```bash
dotnet build
dotnet run --project Watchlist.Api --launch-profile http
```

The API listens on **http://localhost:PORT** (the exact URL is printed in the console when it starts).

## Running the tests

```bash
dotnet test
```

The `Watchlist.Tests` project (xUnit) covers the best-pair logic (every example from the spec, ties, fewer than two items, the same item never used twice, overflow safety, and that the watchlist is not modified), case-insensitive duplicate detection and ordering in the repository, and the validation rules.

## Endpoints

| Method | Route | Success | Errors |
|---|---|---|---|
| `POST` | `/watchlist-items` | `201 Created` with the saved item | `400` validation, `409` duplicate symbol |
| `GET` | `/watchlist-items` | `200 OK` with all items (empty array if none) | – |
| `GET` | `/watchlist-items/best-pair?targetTotal={amount}` | `200 OK` with the best pair, or the "No matching pair" result | `400` validation |

Example item:

```json
{ "symbol": "MSFT", "targetPrice": 120, "note": "Watch for earnings" }
```

All error responses use the standard ProblemDetails JSON format. Validation errors (400) list every invalid field with a message, for example:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Symbol": [ "Symbol must be at most 10 characters." ]
  }
}
```

## Verifying the behavior

The file **`Watchlist.Api/Watchlist.Api.http`** contains every request used to verify the required behavior and validations. In Visual Studio, open it while the API is running and click **Send request** above each request, top to bottom. (VS Code with the REST Client extension and JetBrains Rider can also run `.http` files.)

It covers:

| # | Scenario | Expected |
|---|---|---|
| 1 | List when empty | `200 []` |
| 2 | Add `msft` | `201`, stored as `MSFT` |
| 3 | Add `MsFt` again | `409 Conflict` |
| 4–5 | Missing / whitespace-only symbol | `400` |
| 6 | Symbol longer than 10 characters | `400` |
| 7–8 | Zero / negative target price | `400` |
| 9 | Note longer than 250 characters | `400` |
| 10 | Missing target price | `400` |
| 11 | Add AAPL 80, NVDA 70, IBM 30 | `201` each |
| 12 | List all | `200`, 4 items sorted by symbol |
| 13 | `targetTotal=200` (exact match) | AAPL + MSFT, `200` |
| 14 | `targetTotal=155` (closest match) | AAPL + NVDA, `150` |
| 15 | `targetTotal=90` (no pair qualifies) | `200`, `items: []`, `combinedTargetPrice: null`, `message: "No matching pair"` |
| 16 | `targetTotal=5000` (larger than every pair) | AAPL + MSFT, `200` |
| 17–20 | Missing / zero / negative / non-numeric `targetTotal` | `400` |

Equivalent `curl` examples (replace `PORT`):

```bash
curl -i -X POST http://localhost:PORT/watchlist-items -H "Content-Type: application/json" -d "{\"symbol\":\"msft\",\"targetPrice\":120}"
curl -i http://localhost:PORT/watchlist-items
curl -i "http://localhost:PORT/watchlist-items/best-pair?targetTotal=155"
```

## Best-pair logic

Implemented in `Watchlist.Api/Services/BestPairFinder.cs` as a pure function with no side effects.

1. **Check every pair once.** Two nested loops, where the inner index always starts after the outer one (`j = i + 1`). This means an item is never paired with itself and each pair is checked exactly once.
2. **Skip pairs that exceed `targetTotal`.** The check is written as `a > targetTotal - b` instead of `a + b > targetTotal`. It is mathematically the same, but it cannot overflow `decimal` when very large prices are stored.
3. **Keep the best qualifying pair.** A higher combined total always wins. An exact match needs no special case: a pair equal to `targetTotal` is automatically the highest allowed total.
4. **Ties.** The two symbols inside each pair are sorted alphabetically first. When two pairs have the same total, the pair whose first symbol comes first alphabetically wins; if the first symbols are equal, the second symbols decide. Comparison is ordinal (symbols are always uppercase). The tie rule is explicit in code, so the result does not depend on the order items are stored in.
   - Example: AAA 40, BBB 60, CCC 50, DDD 50 with `targetTotal=100` returns AAA + BBB.
   - Note: the spec's "closest match" example (`targetTotal=155`) also contains a tie: AAPL + NVDA and IBM + MSFT both total 150. AAPL + NVDA is returned because of this tie rule.
5. **No qualifying pair.** If there are fewer than two items, the loops never produce a candidate; if every pair exceeds `targetTotal`, all are skipped. In both cases the endpoint returns `200 OK` with an empty `items` array, `combinedTargetPrice: null` and `message: "No matching pair"`.
6. **The watchlist is never modified.** The finder only reads a snapshot copy of the items, and items are immutable records.

## Assumptions

- The symbol is trimmed and converted to uppercase using culture-invariant rules (`" msft "` is stored as `MSFT`). The 10-character limit is checked on the value as submitted.
- Symbols are not otherwise format-checked (for example, `BRK.B` is accepted).
- The note is trimmed; an empty or whitespace-only note is stored as `null`.
- `GET /watchlist-items` returns items sorted alphabetically by symbol, so the output is predictable.
- In the best-pair result, the two items are returned in alphabetical order, and `message` is `null` when a pair is found (the spec only defines a message for the no-match case).
- `POST` returns `201` with the saved item in the body but no `Location` header, because there is no endpoint to get a single item.
- There is no upper limit on `targetPrice` / `targetTotal` and no limit on decimal places.
- Storage is a singleton in-memory, thread-safe dictionary; data is per application instance and is lost on restart.

## Design decisions

- **Controllers + `[ApiController]`:** invalid input is rejected automatically with `400` and a ProblemDetails body before the action runs.
- **Separate request contract and model:** `CreateWatchlistItemRequest` carries the validation rules and may be invalid; `WatchlistItem` is an immutable record that is only created from valid input.
- **Nullable `decimal?` on inputs:** a missing value is reported as "required" instead of silently becoming `0` and being reported as "must be greater than zero".
- **`decimal` for prices:** exact base-10 arithmetic, important for exact-match comparisons.
- **`ConcurrentDictionary` with `StringComparer.OrdinalIgnoreCase`:** duplicate detection is case-insensitive, and `TryAdd` checks and inserts in one atomic step, so two simultaneous requests for the same symbol cannot both succeed.
- **`IWatchlistRepository` interface:** storage can be replaced (for example, with a database) without changing the controller.

## Project structure

```
InstrumentWatchlist.slnx
global.json
Watchlist.Api/
├── Controllers/WatchlistItemsController.cs   HTTP layer: routes and status codes
├── Contracts/                                Request/response shapes
│   ├── CreateWatchlistItemRequest.cs
│   └── BestPairResponse.cs
├── Models/                                   WatchlistItem, ItemPair
├── Services/                                 Repository and BestPairFinder
├── Validation/GreaterThanZeroAttribute.cs
├── Program.cs
└── Watchlist.Api.http                        Verification requests
```

## Issue encountered

After installing the .NET 10 SDK, `dotnet --version` printed `11.0.100`, because a newer .NET 11 SDK was also installed and the `dotnet` command uses the newest SDK by default. A project created with it could target .NET 11, and would then fail to build on a reviewer's machine that only has .NET 10.

I confirmed both SDKs with `dotnet --list-sdks`, created the project targeting `net10.0` (LTS), and added a `global.json` that pins SDK `10.0.404` with `rollForward: latestFeature`. Inside the repository, `dotnet --version` now reports 10.0.x, and any machine with a .NET 10 SDK can build it.

## What I would improve with more time

- Unit tests for `BestPairFinder` (all spec examples, ties, fewer than two items, overflow) and integration tests for the endpoints using `WebApplicationFactory`.
- Persistent storage (for example, EF Core with SQLite or SQL Server) behind the existing repository interface.
- Symbol format validation (allowed characters) and checking the length after trimming.
- An interactive API documentation UI (for example, Scalar or Swagger UI) along side Watchlist.Api.http file that includes some tests.
- Split into Domain / Application / Infrastructure / API projects (Clean Architecture) if the API grows; the current folders already follow those boundaries.

## Known limitations

- Data is in memory only and is lost on restart; it is not shared between multiple instances.
- No authentication or authorization.

## Tools and resources used

- **Visual Studio 2026**: IDE, project templates, and the built-in HTTP client (`.http` files) for manual testing.
- **.NET 10 SDK** and the `dotnet` CLI.
- **Git** and **GitHub**.
- **Claude AI**: used as an AI development assistant. It guided me through the project structure and helped me to do the in-memory collection and README text, and explained the design choices. It also helped me with creating some manual tests. I reviewed every file, ran and tested all endpoints myself using the requests in `Watchlist.Api.http`, and I can explain all of the code.
