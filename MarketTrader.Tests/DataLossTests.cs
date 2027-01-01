using System.Text.Json;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Managers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Npgsql;
using NUnit.Framework;

namespace MarketTrader.Tests;

/// <summary>Trouble with Robinhood or the database should cost as little data as possible.</summary>
public class DataLossTests
{
    private static readonly DateTime Day = new(2026, 12, 15);

    private FakeClock _clock;
    private FakeDatabase _database;
    private FakeRobinhood _robinhood;
    private MemoryCache _cache;
    private RobinhoodDataManager _manager;
    private string[] _stocks;
    private Func<Uri, bool> _isDown;
    private HashSet<string> _withoutQuote;
    private Dictionary<string, DailyStockInfo> _stockInfo;
    private HashSet<string> _blackList;

    private TimeSpan Time => _clock.GetUtcNow().TimeOfDay;
    private IEnumerable<StockHistory> SavedRows => _database.Saves.SelectMany(x => x.Rows);

    [SetUp]
    public void SetUp()
    {
        _clock = new FakeClock(Day.AddHours(9));
        _database = new FakeDatabase();
        _robinhood = new FakeRobinhood(Respond);
        _cache = new MemoryCache(new MemoryCacheOptions());
        _manager = new RobinhoodDataManager(_robinhood.CreateService(_clock), _cache,
            Options.Create(new MarketTraderConfiguration()), _database, _clock);
        _stocks = ["AAA", "BBB"];
        _isDown = _ => false;
        _withoutQuote = [];
        _stockInfo = [];
        _blackList = [];
    }

    [TearDown]
    public void TearDown()
    {
        _cache.Dispose();
        _robinhood.Dispose();
    }

    [Test]
    public async Task An_outage_only_costs_the_minutes_it_lasts()
    {
        _isDown = _ => Time >= new TimeSpan(10, 0, 0) && Time < new TimeSpan(10, 30, 0);

        await RunWorkerFrom(new TimeSpan(8, 0, 0));

        var minutes = SavedRows.Select(x => MinuteOfDay(x.UpdatedAt)).Distinct().Order().ToList();
        Assert.That(minutes.First(), Is.EqualTo("08:31").Or.EqualTo("08:30"));
        Assert.That(minutes, Does.Contain("09:59"));
        Assert.That(minutes.Where(x => string.CompareOrdinal(x, "10:00") >= 0 && string.CompareOrdinal(x, "10:30") < 0), Is.Empty);
        Assert.That(minutes, Does.Contain("10:31").Or.Contain("10:32"));
        Assert.That(minutes.Last(), Is.EqualTo("14:55").Or.EqualTo("14:56"));
    }

    [Test]
    public async Task An_outage_at_the_start_of_the_day_does_not_end_it()
    {
        _isDown = _ => Time < new TimeSpan(8, 45, 0);

        await RunWorkerFrom(new TimeSpan(8, 0, 0));

        Assert.That(SavedRows.Count(), Is.GreaterThan(600));
    }

    [Test]
    public async Task An_empty_stock_list_is_tried_again_once_a_minute()
    {
        _stocks = [];

        await RunWorkerFrom(new TimeSpan(14, 46, 0));

        Assert.That(_robinhood.Requests, Has.Count.InRange(9, 12));

        _stocks = ["AAA"];
        await RunWorkerFrom(new TimeSpan(14, 46, 0));

        Assert.That(SavedRows, Is.Not.Empty);
    }

    [Test]
    public async Task One_failed_request_does_not_lose_the_other_stocks()
    {
        _stocks = [.. Enumerable.Range(1, 250).Select(x => $"S{x}")];
        _isDown = uri => uri.AbsolutePath == "/quotes/" && FakeRobinhood.SymbolsIn(uri).Contains("S150");

        await Round();
        Assert.That(SavedRows.Count(), Is.EqualTo(150));

        _isDown = _ => false;
        await Round();
        Assert.That(SavedRows.Select(x => x.Symbol).Distinct().Count(), Is.EqualTo(250));
    }

    [Test]
    public async Task A_bad_value_only_loses_its_own_row()
    {
        _stocks = [.. Enumerable.Range(1, 250).Select(x => $"S{x}")];
        _database.BadSymbols = ["S7", "S200"];

        await Round();

        Assert.That(SavedRows.Select(x => x.Symbol), Is.EquivalentTo(_stocks.Except(["S7", "S200"])));

        // The bad rows must not be carried into the next round.
        _database.BadSymbols = [];
        _database.Saves.Clear();
        await Round();
        Assert.That(SavedRows.Count(), Is.EqualTo(250));
    }

    [Test]
    public async Task A_failed_save_is_repeated_next_round()
    {
        _database.Failure = new NpgsqlException("connection refused");
        await Round();
        await Round();
        Assert.That(SavedRows, Is.Empty);

        _database.Failure = null;
        await Round();

        Assert.That(SavedRows.Count(x => x.Symbol == "AAA"), Is.EqualTo(3));
        Assert.That(SavedRows.Select(x => (x.Symbol, x.UpdatedAt)), Is.Unique);

        _database.Saves.Clear();
        await Round();
        Assert.That(SavedRows.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Unsaved_rows_are_saved_even_without_new_quotes()
    {
        _database.Failure = new NpgsqlException("connection refused");
        await Round();

        _database.Failure = null;
        _isDown = _ => true;
        await Round();

        Assert.That(SavedRows.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task A_missing_stock_is_asked_for_again_after_15_minutes()
    {
        _withoutQuote.Add("BBB");
        await Round();
        _withoutQuote.Clear();

        _clock.Advance(TimeSpan.FromMinutes(10));
        await Round();
        Assert.That(SavedRows.Select(x => x.Symbol), Does.Not.Contain("BBB"));

        _clock.Advance(TimeSpan.FromMinutes(5));
        await Round();
        Assert.That(SavedRows.Select(x => x.Symbol), Does.Contain("BBB"));
    }

    private static string MinuteOfDay(DateTime quoteTime) => quoteTime.AddHours(-6).ToString("HH:mm");

    private async Task RunWorkerFrom(TimeSpan start)
    {
        _clock.Set(Day + start);
        var worker = new WorkerManager(_manager, _robinhood.CreateService(_clock), _database, _clock);
        await worker.ActiveStockMarket(default);
        Assert.That(Time, Is.GreaterThan(new TimeSpan(14, 55, 0)).And.LessThan(new TimeSpan(14, 58, 0)));
    }

    private async Task Round()
    {
        var instruments = _stocks.Select(x => new Instrument
        {
            Url = Json.UrlOf(x), State = "active", Tradeable = true, Tradability = "tradable", Symbol = x, Type = "stock"
        }).ToList();
        await _manager.StartTrading("", instruments, [], _stockInfo, _blackList, default);
        _clock.Advance(TimeSpan.FromSeconds(1));
    }

    // The clock runs in Central time, so quotes are stamped six hours later in UTC.
    private string Respond(Uri uri)
    {
        if (_isDown(uri))
            return null;

        return uri.AbsolutePath switch
        {
            "/instruments/" => JsonSerializer.Serialize(new { next = (string)null, results = _stocks.Select(x => Json.Instrument(x)) }),
            "/fundamentals/" => Json.Results(FakeRobinhood.SymbolsIn(uri).Select(x => Json.Fundamental(x))),
            "/quotes/" => Json.Results(FakeRobinhood.SymbolsIn(uri).Select(x =>
                _withoutQuote.Contains(x) ? null : Json.Quote(x, _clock.GetUtcNow().AddHours(6).ToString("yyyy-MM-ddTHH:mm:ssZ")))),
            _ => null
        };
    }
}
