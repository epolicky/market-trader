using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MarketTrader.Backfill;

public record Bar(
    [property: JsonPropertyName("t")] DateTime Time,
    [property: JsonPropertyName("o")] decimal Open,
    [property: JsonPropertyName("h")] decimal High,
    [property: JsonPropertyName("l")] decimal Low,
    [property: JsonPropertyName("c")] decimal Close,
    [property: JsonPropertyName("v")] decimal Volume);

/// <summary>Downloads historical bars, staying under the free plan's 200 requests a minute.</summary>
public class AlpacaClient(HttpClient http)
{
    private const int SymbolsPerRequest = 200;
    private const int MaxAttempts = 6;
    private static readonly TimeSpan RequestSpacing = TimeSpan.FromMilliseconds(330);

    private readonly SemaphoreSlim _pace = new(1, 1);
    private DateTime _nextRequest = DateTime.MinValue;
    private int _requests;

    public int Requests => _requests;

    public async Task<Dictionary<string, List<Bar>>> GetBars(IReadOnlyList<string> symbols, string timeframe,
        string adjustment, DateTime startUtc, DateTime endUtc, DateTime asOf, CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, List<Bar>>();
        var options = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken };

        await Parallel.ForEachAsync(symbols.Chunk(SymbolsPerRequest), options, async (chunk, token) =>
        {
            string? pageToken = null;
            do
            {
                var url = $"v2/stocks/bars?symbols={Uri.EscapeDataString(string.Join(',', chunk))}" +
                          $"&timeframe={timeframe}&adjustment={adjustment}&feed=sip&limit=10000" +
                          $"&start={startUtc:yyyy-MM-ddTHH:mm:ssZ}&end={endUtc:yyyy-MM-ddTHH:mm:ssZ}&asof={asOf:yyyy-MM-dd}";
                if (pageToken != null)
                    url += $"&page_token={Uri.EscapeDataString(pageToken)}";

                var page = await GetPage(url, token);
                lock (result)
                {
                    foreach (var (symbol, bars) in page.Bars ?? [])
                    {
                        if (!result.TryGetValue(symbol, out var list))
                            result[symbol] = list = [];
                        list.AddRange(bars);
                    }
                }

                pageToken = page.NextPageToken;
            } while (!string.IsNullOrEmpty(pageToken));
        });

        return result;
    }

    private async Task<BarPage> GetPage(string url, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            await WaitForTurn(cancellationToken);
            Interlocked.Increment(ref _requests);

            string failure;
            try
            {
                using var response = await http.GetAsync(url, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.IsSuccessStatusCode)
                    return JsonSerializer.Deserialize<BarPage>(body) ?? throw new BackfillException("Alpaca sent an empty reply.");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new BackfillException("Alpaca rejected the API keys. Check alpaca.local.json.");

                failure = $"Alpaca returned {(int)response.StatusCode}: {body}";
                if (response.StatusCode != HttpStatusCode.TooManyRequests && (int)response.StatusCode < 500)
                    throw new BackfillException(failure);
            }
            catch (HttpRequestException ex)
            {
                failure = $"Could not reach Alpaca: {ex.Message}";
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                failure = "Alpaca took too long to reply.";
            }

            if (attempt == MaxAttempts)
                throw new BackfillException(failure);
            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
        }
    }

    private async Task WaitForTurn(CancellationToken cancellationToken)
    {
        await _pace.WaitAsync(cancellationToken);
        try
        {
            var wait = _nextRequest - DateTime.UtcNow;
            if (wait > TimeSpan.Zero)
                await Task.Delay(wait, cancellationToken);
            _nextRequest = DateTime.UtcNow + RequestSpacing;
        }
        finally
        {
            _pace.Release();
        }
    }

    private record BarPage(
        [property: JsonPropertyName("bars")] Dictionary<string, List<Bar>>? Bars,
        [property: JsonPropertyName("next_page_token")] string? NextPageToken);
}

/// <summary>A problem to show the user as a plain message.</summary>
public class BackfillException(string message) : Exception(message);
