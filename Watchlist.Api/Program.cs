using Watchlist.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// One shared instance for the whole app lifetime, so saved items persist between requests.
builder.Services.AddSingleton<IWatchlistRepository, InMemoryWatchlistRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();