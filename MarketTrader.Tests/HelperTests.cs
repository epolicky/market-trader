using MarketTrader.Common.Extensions;
using MarketTrader.Common.Helpers;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Helpers.MarketTrader.WorkerService.Helpers;
using NUnit.Framework;

namespace MarketTrader.Tests;

public class DateTimeExtensionsTests
{
    [TestCase("2026-12-18", 1, "2026-12-21")]  // Friday to Monday
    [TestCase("2026-12-19", 1, "2026-12-21")]  // Saturday to Monday
    [TestCase("2026-12-16", 5, "2026-12-23")]
    [TestCase("2026-12-21", -1, "2026-12-18")] // Monday back to Friday
    [TestCase("2026-12-16", 0, "2026-12-16")]
    public void Business_days_skip_weekends(DateTime start, int days, DateTime expected)
    {
        Assert.That(start.AddBusinessDays(days), Is.EqualTo(expected));
        Assert.That(start.SubtractBusinessDays(-days), Is.EqualTo(expected));
    }
}

public class FixedSizedQueueTests
{
    [Test]
    public void Drops_the_oldest_items_when_full()
    {
        var queue = new FixedSizedQueue<int>(3);

        for (var i = 1; i <= 5; i++)
            queue.Enqueue(i);

        Assert.That(queue.ToArray(), Is.EqualTo(new[] { 3, 4, 5 }));
    }
}

public class RetryHelperTests
{
    [Test]
    public async Task Returns_the_first_success()
    {
        var calls = 0;

        var result = await RetryHelper.ExecuteAsync(() => ++calls < 3 ? throw new HttpRequestException("down") : Task.FromResult("ok"), 0, default);

        Assert.That(result, Is.EqualTo("ok"));
        Assert.That(calls, Is.EqualTo(3));
    }

    [Test]
    public async Task Gives_up_after_three_attempts_and_keeps_the_reason()
    {
        var calls = 0;

        var error = await Assert.ThrowsAsync<Exception>(() => RetryHelper.ExecuteAsync<string>(() =>
        {
            calls++;
            throw new HttpRequestException("server is down");
        }, 0, default));

        Assert.That(calls, Is.EqualTo(3));
        Assert.That(error!.Message, Does.Contain("server is down"));
    }

    [Test]
    public async Task Does_not_try_again_once_cancelled()
    {
        using var source = new CancellationTokenSource();
        var calls = 0;

        await Assert.CatchAsync<OperationCanceledException>(() => RetryHelper.ExecuteAsync<string>(() =>
        {
            calls++;
            source.Cancel();
            throw new HttpRequestException("down");
        }, 60000, source.Token));

        Assert.That(calls, Is.EqualTo(1));
    }
}

public class LogHelperTests
{
    [Test]
    public void Creates_the_log_file_when_it_is_missing()
    {
        var path = $"{AppDomain.CurrentDomain.BaseDirectory}ErrorLog.txt"; // the same path LogHelper builds
        File.Delete(path);

        LogHelper.WriteToFile("first line");

        Assert.That(File.ReadAllText(path), Does.Contain("first line"));
    }
}
