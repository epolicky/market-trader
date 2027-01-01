using System.Text.Json;
using MarketTrader.Common.Configurations;
using MarketTrader.WorkerService.Managers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace MarketTrader.Tests;

public class RoundTimingTests
{
    [Test]
    public async Task Rounds_start_every_minute_however_long_they_take()
    {
        var starts = await RunFrom(new TimeSpan(14, 0, 0), _ => TimeSpan.FromSeconds(20));

        Assert.That(starts, Has.Count.EqualTo(56));
        Assert.That(Gaps(starts), Is.All.EqualTo(60));
    }

    [Test]
    public async Task A_round_that_runs_over_delays_only_the_next_one()
    {
        // The third round takes two minutes and ten seconds.
        var starts = await RunFrom(new TimeSpan(14, 45, 0), x => TimeSpan.FromSeconds(x == 3 ? 130 : 5));

        Assert.That(Gaps(starts).Take(6), Is.EqualTo(new[] { 60, 60, 130, 50, 60, 60 }));
    }

    private static IEnumerable<double> Gaps(List<DateTimeOffset> starts) => starts.Zip(starts.Skip(1), (a, b) => (b - a).TotalSeconds);

    /// <summary>Runs the worker to the end of the day and returns when each round started.</summary>
    private static async Task<List<DateTimeOffset>> RunFrom(TimeSpan time, Func<int, TimeSpan> lengthOfRound)
    {
        var clock = new FakeClock(new DateTime(2026, 12, 15) + time);
        var starts = new List<DateTimeOffset>();
        using var robinhood = new FakeRobinhood(uri =>
        {
            switch (uri.AbsolutePath)
            {
                case "/instruments/":
                    return JsonSerializer.Serialize(new { next = (string)null, results = new[] { Json.Instrument("AAA") } });
                case "/fundamentals/":
                    starts.Add(clock.GetUtcNow());
                    return Json.Results([Json.Fundamental("AAA")]);
                default:
                    clock.Advance(lengthOfRound(starts.Count));
                    return Json.Results([Json.Quote("AAA", clock.GetUtcNow().AddHours(6).ToString("yyyy-MM-ddTHH:mm:ssZ"))]);
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var database = new FakeDatabase();
        var service = robinhood.CreateService(clock);
        var manager = new RobinhoodDataManager(service, cache, Options.Create(new MarketTraderConfiguration()), database, clock);

        await new WorkerManager(manager, service, database, clock).ActiveStockMarket(default);

        return starts;
    }
}