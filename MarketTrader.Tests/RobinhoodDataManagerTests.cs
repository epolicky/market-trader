using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoMapper;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.Common.MappingProfiles;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Managers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace MarketTrader.Tests;

public class RobinhoodDataManagerTests
{
    private readonly Dictionary<string, DailyStockInfo> _stockInfo = [];
    private readonly HashSet<string> _blackList = [];
    private readonly Dictionary<string, object> _fundamentals = [];
    private readonly Dictionary<string, object> _quotes = [];
    private readonly List<object> _instruments = [];
    private MemoryCache _cache;
    private FakeDatabase _database;
    private FakeRobinhood _robinhood;
    private RobinhoodDataManager _manager;
    private IMapper _mapper;

    [SetUp]
    public void SetUp()
    {
        _stockInfo.Clear();
        _blackList.Clear();
        _fundamentals.Clear();
        _quotes.Clear();
        _instruments.Clear();

        _cache = new MemoryCache(new MemoryCacheOptions());
        _database = new FakeDatabase();
        _robinhood = new FakeRobinhood(Respond);
        _mapper = new MapperConfiguration(x => x.AddProfile<StockHistoryMappingProfile>()).CreateMapper();
        _manager = new RobinhoodDataManager(_robinhood.CreateService(), _cache, _mapper,
            Options.Create(new MarketTraderConfiguration()), _database);
    }

    [TearDown]
    public void TearDown()
    {
        _cache.Dispose();
        _robinhood.Dispose();
    }

    [Test]
    public async Task Only_active_tradable_stocks_are_followed()
    {
        _instruments.AddRange([
            Json.Instrument("GOOD"),
            Json.Instrument("DEAD", state: "inactive"),
            Json.Instrument("HALT", tradeable: false),
            Json.Instrument("CLOSE", tradability: "position_closing_only"),
            Json.Instrument("FUND", type: "etp"),
            Json.Instrument("")
        ]);

        var instruments = await _manager.GetAllInstrumentsAsync(default);

        Assert.That(instruments.Select(x => x.Symbol), Is.EqualTo(new[] { "GOOD" }));
    }

    [Test]
    public async Task The_stock_list_is_downloaded_once()
    {
        _instruments.Add(Json.Instrument("AAA"));

        await _manager.GetAllInstrumentsAsync(default);
        await _manager.GetAllInstrumentsAsync(default);

        Assert.That(_robinhood.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Saves_details_and_quote_as_one_row()
    {
        AddStock("AAA");

        await Trade("AAA");

        var (table, rows) = _database.Saves.Single();
        var row = rows.Single();
        Assert.That(table, Is.EqualTo("stock_history"));
        Assert.That(row.Symbol, Is.EqualTo("AAA"));
        Assert.That(row.Open, Is.EqualTo(10.5f));
        Assert.That(row.High, Is.EqualTo(11.25f));
        Assert.That(row.Low, Is.EqualTo(10.1f));
        Assert.That(row.Volume, Is.EqualTo(123456f));
        Assert.That(row.AverageVolume, Is.EqualTo(500000));
        Assert.That(row.High52Weeks, Is.EqualTo(20f));
        Assert.That(row.Low52Weeks, Is.EqualTo(5f));
        Assert.That(row.MarketCap, Is.EqualTo(1.5e9));
        Assert.That(row.AskPrice, Is.EqualTo(11.02f));
        Assert.That(row.AskSize, Is.EqualTo(300));
        Assert.That(row.BidPrice, Is.EqualTo(11f));
        Assert.That(row.BidSize, Is.EqualTo(200));
        Assert.That(row.LastTradePrice, Is.EqualTo(11.01f));
        Assert.That(row.LastExtendedHoursTradePrice, Is.Null);
        Assert.That(row.PreviousClose, Is.EqualTo(10f));
        Assert.That(row.UpdatedAt, Is.EqualTo(new DateTime(2026, 12, 15, 15, 0, 0)));
    }

    // Saving builds its column list from these names, so a renamed property would stop every save.
    [Test]
    public void Saved_columns_match_the_database_table()
    {
        var columns = typeof(StockHistory).GetProperties().Select(x => x.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? x.Name);

        Assert.That(columns, Is.EquivalentTo(new[]
        {
            "symbol", "open", "high", "low", "volume", "average_volume", "high_52_weeks", "low_52_weeks", "market_cap",
            "ask_price", "ask_size", "bid_price", "bid_size", "last_trade_price", "last_extended_hours_trade_price",
            "previous_close", "updated_at"
        }));
    }

    [Test]
    public async Task A_stock_without_details_does_not_mix_up_the_others()
    {
        AddStock("AAA");
        AddStock("BBB");
        _fundamentals["AAA"] = null;

        await Trade("AAA", "BBB");

        Assert.That(SavedSymbols(), Is.EqualTo(new[] { "BBB" }));
        Assert.That(_blackList, Is.EqualTo(new[] { "AAA" }));
    }

    [Test]
    public async Task Skipped_stocks_are_not_requested_again()
    {
        AddStock("AAA");
        AddStock("BBB");
        _quotes["BBB"] = null;

        await Trade("AAA", "BBB");
        await Trade("AAA", "BBB");

        Assert.That(_robinhood.SymbolsRequestedFrom("/quotes/").Last(), Is.EqualTo(new[] { "AAA" }));
        Assert.That(_robinhood.SymbolsRequestedFrom("/fundamentals/").Last(), Is.EqualTo(new[] { "AAA" }));
    }

    [TestCase("176000.000000", false)]
    [TestCase("176001.000000", true)]
    [TestCase(null, false)]
    public async Task Thinly_traded_stocks_are_skipped(string averageVolume, bool saved)
    {
        AddStock("AAA");
        _fundamentals["AAA"] = Json.Fundamental("AAA", averageVolume);

        await Trade("AAA");

        Assert.That(_database.Saves.Any(), Is.EqualTo(saved));
    }

    [TestCase("2026-12-15T13:30:00Z", false)]
    [TestCase("2026-12-15T13:30:01Z", true)]
    [TestCase("2026-12-15T20:59:59Z", true)]
    [TestCase("2026-12-15T21:00:00Z", false)]
    public async Task Only_quotes_from_market_hours_are_saved(string updatedAt, bool saved)
    {
        AddStock("AAA");
        _quotes["AAA"] = Json.Quote("AAA", updatedAt);

        await Trade("AAA");

        Assert.That(_database.Saves.Any(), Is.EqualTo(saved));
    }

    [Test]
    public async Task Only_stocks_with_a_newer_quote_are_saved_again()
    {
        AddStock("AAA");
        AddStock("BBB");
        await Trade("AAA", "BBB");

        _quotes["BBB"] = Json.Quote("BBB", "2026-12-15T15:01:00Z");
        await Trade("AAA", "BBB");

        Assert.That(_database.Saves, Has.Count.EqualTo(2));
        Assert.That(SavedSymbols(), Is.EqualTo(new[] { "BBB" }));
    }

    [Test]
    public async Task Requests_hold_at_most_100_stocks_and_miss_none()
    {
        var symbols = Enumerable.Range(1, 250).Select(x => $"S{x}").ToArray();
        foreach (var symbol in symbols)
            AddStock(symbol);

        await Trade(symbols);

        foreach (var path in new[] { "/quotes/", "/fundamentals/" })
            Assert.That(_robinhood.SymbolsRequestedFrom(path).Select(x => x.Length), Is.EquivalentTo(new[] { 100, 100, 50 }));
        Assert.That(SavedSymbols(), Is.EquivalentTo(symbols));
    }

    [Test]
    public async Task A_failed_save_does_not_stop_the_service()
    {
        AddStock("AAA");
        _database.Failure = new InvalidOperationException("numeric field overflow");
        await Trade("AAA");

        _database.Failure = null;
        _quotes["AAA"] = Json.Quote("AAA", "2026-12-15T15:01:00Z");
        await Trade("AAA");

        Assert.That(SavedSymbols(), Is.EqualTo(new[] { "AAA" }));
    }

    [Test]
    public async Task The_worker_returns_when_there_are_no_stocks()
    {
        var worker = new WorkerManager(_manager, _mapper, _robinhood.CreateService(), _database);

        await worker.ActiveStockMarket(default);

        Assert.That(_robinhood.Requests, Has.Count.EqualTo(1));
        Assert.That(_database.Saves, Is.Empty);
    }

    private void AddStock(string symbol)
    {
        _fundamentals[symbol] = Json.Fundamental(symbol);
        _quotes[symbol] = Json.Quote(symbol);
    }

    private IEnumerable<string> SavedSymbols() => _database.Saves.Last().Rows.Select(x => x.Symbol);

    private Task Trade(params string[] symbols)
    {
        var instruments = symbols.Select(x => new Instrument
        {
            Url = Json.UrlOf(x), State = "active", Tradeable = true, Tradability = "tradable", Symbol = x, Type = "stock"
        }).ToList();
        return _manager.StartTrading("", instruments, [], _stockInfo, _blackList, default);
    }

    private string Respond(Uri uri) => uri.AbsolutePath switch
    {
        "/instruments/" => JsonSerializer.Serialize(new { next = (string)null, results = _instruments }),
        "/fundamentals/" => Json.Results(FakeRobinhood.SymbolsIn(uri).Select(x => _fundamentals[x])),
        "/quotes/" => Json.Results(FakeRobinhood.SymbolsIn(uri).Select(x => _quotes[x])),
        _ => null
    };
}
