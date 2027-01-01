using System.Net;
using System.Text;
using System.Text.Json;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.Common.Services;
using MarketTrader.WorkerService.Services;
using Microsoft.Extensions.Options;
using Npgsql;

namespace MarketTrader.Tests;

/// <summary>Answers requests from memory, so no test can reach the real Robinhood.</summary>
public sealed class FakeRobinhood : HttpMessageHandler, IHttpClientFactory
{
    public const string BaseUrl = "https://robinhood.test";

    private readonly Func<Uri, string> _respond;
    private readonly List<Uri> _requests = [];

    public FakeRobinhood(Func<Uri, string> respond) => _respond = respond;

    public IReadOnlyList<Uri> Requests
    {
        get { lock (_requests) return _requests.ToList(); }
    }

    public IEnumerable<string[]> SymbolsRequestedFrom(string path) => Requests
        .Where(x => x.AbsolutePath == path)
        .Select(SymbolsIn);

    public static string[] SymbolsIn(Uri uri) => uri.Query.Replace("?symbols=", "").Split(',');

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    public RobinhoodService CreateService(TimeProvider timeProvider = null) => new(this, Options.Create(new RobinhoodConfiguration
    {
        BaseUrl = BaseUrl,
        ClientID = "",
        DeviceToken = "",
        Username = "",
        Password = "",
        AccountNumber = ""
    }), timeProvider ?? TimeProvider.System);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        lock (_requests) _requests.Add(request.RequestUri!);

        var body = _respond(request.RequestUri!);
        return Task.FromResult(body == null
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }
}

/// <summary>Keeps rows in memory instead of writing them to PostgreSQL.</summary>
public sealed class FakeDatabase() : PostgresService(null!)
{
    public List<(string Table, List<StockHistory> Rows)> Saves { get; } = [];
    public Exception Failure { get; set; }

    /// <summary>Saves containing these stocks fail the way PostgreSQL does when a number is too big.</summary>
    public HashSet<string> BadSymbols { get; set; } = [];

    public override Task BulkInsert<T>(List<T> entities, string tableName, CancellationToken cancellationToken)
    {
        if (Failure != null)
            throw Failure;

        var rows = entities.Cast<StockHistory>().ToList();
        if (rows.Any(x => BadSymbols.Contains(x.Symbol)))
            throw new PostgresException("numeric field overflow", "ERROR", "ERROR", PostgresErrorCodes.NumericValueOutOfRange);

        Saves.Add((tableName, rows));
        return Task.CompletedTask;
    }
}

/// <summary>A clock that jumps ahead instead of waiting. Its local time is the time it is set to.</summary>
public sealed class FakeClock(DateTime start) : TimeProvider
{
    private readonly object _lock = new();
    private DateTimeOffset _now = new(start, TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow()
    {
        lock (_lock) return _now;
    }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => GetUtcNow().Ticks;

    public void Set(DateTime now)
    {
        lock (_lock) _now = new DateTimeOffset(now, TimeSpan.Zero);
    }

    public void Advance(TimeSpan time)
    {
        lock (_lock) _now += time;
    }

    public override ITimer CreateTimer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
    {
        // Requests that wait at the same moment wait together, so they move the clock only once.
        var due = GetUtcNow() + dueTime;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            lock (_lock) if (_now < due) _now = due;
            callback(state);
        });
        return new StoppedTimer();
    }

    private sealed class StoppedTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;
        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }
}

/// <summary>Response bodies shaped like Robinhood's, which sends most numbers as text.</summary>
public static class Json
{
    public static string UrlOf(string symbol) => $"{FakeRobinhood.BaseUrl}/instruments/{symbol}/";

    public static string Results(IEnumerable<object> items) => JsonSerializer.Serialize(new { results = items });

    public static object Instrument(string symbol, string state = "active", bool tradeable = true,
        string tradability = "tradable", string type = "stock") =>
        new { url = UrlOf(symbol), state, tradeable, tradability, symbol, type };

    public static object Fundamental(string symbol, string averageVolume = "500000.000000", string volume = "123456.000000") => new
    {
        open = "10.500000",
        high = "11.250000",
        low = "10.100000",
        volume,
        average_volume = averageVolume,
        high_52_weeks = "20.000000",
        low_52_weeks = "5.000000",
        market_cap = "1500000000.000000",
        pb_ratio = (string)null,
        instrument = UrlOf(symbol),
        sector = "Finance",
        industry = "Banks"
    };

    public static object Quote(string symbol, string updatedAt = "2026-12-15T15:00:00Z", string lastTradePrice = "11.010000") => new
    {
        ask_price = "11.020000",
        ask_size = 300,
        bid_price = "11.000000",
        bid_size = 200,
        last_trade_price = lastTradePrice,
        last_extended_hours_trade_price = (string)null,
        previous_close = "10.000000",
        adjusted_previous_close = "10.000000",
        symbol,
        updated_at = updatedAt
    };
}
