using System.Text.Json;
using NUnit.Framework;

namespace MarketTrader.Tests;

public class RobinhoodServiceTests
{
    [Test]
    public async Task Instruments_are_read_from_every_page()
    {
        const string secondPage = FakeRobinhood.BaseUrl + "/instruments/?cursor=2";
        var robinhood = new FakeRobinhood(uri => JsonSerializer.Serialize(uri.Query == ""
            ? new { next = secondPage, results = new[] { Json.Instrument("AAA") } }
            : new { next = (string)null, results = new[] { Json.Instrument("BBB") } }));

        var instruments = await robinhood.CreateService().GetInstrumentsAsync(default);

        Assert.That(instruments.Select(x => x.Symbol), Is.EqualTo(new[] { "AAA", "BBB" }));
        Assert.That(robinhood.Requests, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Details_read_numbers_sent_as_text_and_skip_empty_results()
    {
        var robinhood = new FakeRobinhood(_ => Json.Results([Json.Fundamental("AAA"), null]));

        var details = (await robinhood.CreateService().GetStockDetailsAsync("", ["AAA", "BBB"], default)).ToList();

        Assert.That(robinhood.Requests.Single().ToString(), Is.EqualTo(FakeRobinhood.BaseUrl + "/fundamentals/?symbols=AAA,BBB"));
        Assert.That(details, Has.Count.EqualTo(1));
        Assert.That(details[0].Open, Is.EqualTo(10.5f));
        Assert.That(details[0].MarketCap, Is.EqualTo(1.5e9));
        Assert.That(details[0].PbRatio, Is.Null);
    }

    [Test]
    public async Task Quotes_read_numbers_and_utc_times()
    {
        var robinhood = new FakeRobinhood(_ => Json.Results([Json.Quote("AAA", "2026-12-15T15:00:00Z")]));

        var quote = (await robinhood.CreateService().GetQuotesAsync("", ["AAA"], default)).Single();

        Assert.That(robinhood.Requests.Single().ToString(), Is.EqualTo(FakeRobinhood.BaseUrl + "/quotes/?symbols=AAA"));
        Assert.That(quote.BidPrice, Is.EqualTo(11f));
        Assert.That(quote.BidSize, Is.EqualTo(200));
        Assert.That(quote.LastExtendedHoursTradePrice, Is.Null);
        Assert.That(quote.UpdatedAt, Is.EqualTo(new DateTime(2026, 12, 15, 15, 0, 0)));
        Assert.That(quote.UpdatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [Test]
    public async Task An_error_response_is_not_treated_as_data()
    {
        var service = new FakeRobinhood(_ => null).CreateService();

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetQuotesAsync("", ["AAA"], default));
        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetStockDetailsAsync("", ["AAA"], default));
    }
}
