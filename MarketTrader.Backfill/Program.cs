using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using MarketTrader.Backfill;
using MarketTrader.Common.Helpers;
using Npgsql;

const string usage = """
    Fills gaps in stock_history with Alpaca's free historical data.

      status  --from 2026-12-01 --to 2026-12-30           Show missing minutes (no Alpaca keys needed)
      compare --from 2026-12-15                           Check Alpaca's numbers against a day you already have
      run     --from 2026-12-09 --to 2026-12-29           Download and report, without saving
      run     --from 2026-12-09 --to 2026-12-29 --write   Download and add the missing rows
    """;

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };

try
{
    return await Run(args, cancel.Token);
}
catch (BackfillException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Stopped. Days already reported as saved are complete; the rest were not changed.");
    return 1;
}

static async Task<int> Run(string[] args, CancellationToken token)
{
    var command = args.FirstOrDefault();
    if (command is not ("status" or "compare" or "run"))
    {
        Console.WriteLine(usage);
        return command is null ? 0 : 1;
    }

    var write = false;
    DateTime? from = null, to = null;
    for (var i = 1; i < args.Length; i++)
    {
        if (args[i] == "--write" && command == "run") write = true;
        else if (args[i] == "--from" && i + 1 < args.Length) from = ParseDate(args[++i]);
        else if (args[i] == "--to" && i + 1 < args.Length) to = ParseDate(args[++i]);
        else throw new BackfillException($"Unknown option: {args[i]}\n\n{usage}");
    }

    if (from is null)
        throw new BackfillException($"--from is required.\n\n{usage}");
    var first = from.Value;
    var last = command == "compare" ? first : to ?? first;
    if (last < first || (last - first).TotalDays > 92)
        throw new BackfillException("--to must be on or after --from, and at most three months later.");

    var settings = Settings.Load();
    await using var dataSource = NpgsqlDataSource.Create(settings.ConnectionString);
    var store = new StockHistoryStore(dataSource);

    // Today only counts once trading is over and the free plan's 15-minute delay has passed.
    var nowCentral = RowBuilder.ToCentral(DateTime.UtcNow);
    var days = Enumerable.Range(0, (last - first).Days + 1).Select(x => first.AddDays(x))
        .Where(x => x.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !MarketCalendar.IsMarketHoliday(x))
        .Where(x => x + MarketCalendar.GetStopTime(x) + TimeSpan.FromMinutes(20) < nowCentral)
        .ToList();
    if (days.Count == 0)
        throw new BackfillException("There are no finished trading days in that range.");

    // Look a week either side for days with enough data to hold the full list of stocks.
    var counts = await store.GetMinuteCounts(first.AddDays(-7), last.AddDays(7), token);
    var fullDays = counts.GroupBy(x => x.Key.Date).Where(x => x.Sum(y => y.Value) > 100_000 || settings.IsTest)
        .Select(x => x.Key).ToList();
    if (fullDays.Count == 0)
        throw new BackfillException("No full day of saved data was found within a week of that range.");

    // The nearest full days before and after each target day, so that new and delisted stocks are both included.
    var saved = new Dictionary<DateTime, Dictionary<string, MarketCapSample?>>();
    async Task<List<Dictionary<string, MarketCapSample?>>> Neighbours(DateTime day)
    {
        var picks = new[] { fullDays.Where(x => x <= day).DefaultIfEmpty().Max(), fullDays.Where(x => x > day).DefaultIfEmpty().Min() }
            .Where(x => x != default).OrderBy(x => Math.Abs((x - day).TotalDays)).ToList();
        foreach (var pick in picks.Where(x => !saved.ContainsKey(x)))
            saved[pick] = await store.GetSymbols(pick, token);
        return picks.Select(x => saved[x]).ToList();
    }

    saved[fullDays.Max()] = await store.GetSymbols(fullDays.Max(), token);
    var usualSymbols = saved[fullDays.Max()].Count;

    var work = new List<(DateTime Day, HashSet<DateTime> Gaps, Dictionary<string, MarketCapSample?> Symbols)>();
    foreach (var day in days)
    {
        var gaps = StockHistoryStore.FindGaps(day, counts, usualSymbols);
        if (command == "status")
        {
            var minutes = (int)(MarketCalendar.GetStopTime(day) - RowBuilder.MarketOpen).TotalMinutes;
            Console.WriteLine($"{day:ddd yyyy-MM-dd}  missing {gaps.Count,3} of {minutes} minutes{Describe(gaps)}");
            continue;
        }

        if (gaps.Count == 0 && command != "compare")
            continue;

        var symbols = new Dictionary<string, MarketCapSample?>();
        foreach (var neighbour in await Neighbours(day))
            foreach (var (symbol, sample) in neighbour.Where(x => Regex.IsMatch(x.Key, @"^[A-Z]+(\.[A-Z]+)?$")))
                if (symbols.GetValueOrDefault(symbol) is null)
                    symbols[symbol] = sample;
        work.Add((day, gaps, symbols));
    }

    if (command == "status")
        return 0;
    if (work.Count == 0)
    {
        Console.WriteLine("Nothing is missing in that range.");
        return 0;
    }

    using var http = settings.CreateAlpacaHttpClient();
    var alpaca = new AlpacaClient(http);

    Console.WriteLine($"Downloading daily history for {work.Count} day(s)...");
    var allSymbols = work.SelectMany(x => x.Symbols.Keys).Distinct().Order().ToList();
    var historyStart = RowBuilder.ToUtc(work[0].Day.AddYears(-1).AddDays(-7));
    var historyEnd = RowBuilder.ToUtc(work[^1].Day.AddDays(1)).AddSeconds(-1);
    var raw = await alpaca.GetBars(allSymbols, "1Day", "raw", historyStart, historyEnd, work[^1].Day, token);
    var adjusted = await alpaca.GetBars(allSymbols, "1Day", "split", historyStart, historyEnd, work[^1].Day, token);

    foreach (var (day, gaps, symbols) in work)
    {
        var bars = await alpaca.GetBars(symbols.Keys.Order().ToList(), "1Min", "raw", RowBuilder.ToUtc(day.AddHours(3)),
            RowBuilder.ToUtc(day + MarketCalendar.GetStopTime(day)).AddMinutes(-1), day, token);

        var rows = new List<Row>();
        foreach (var (symbol, minuteBars) in bars.Where(x => symbols.ContainsKey(x.Key)))
        {
            var history = new RowBuilder.DailyHistory(raw.GetValueOrDefault(symbol) ?? [], adjusted.GetValueOrDefault(symbol) ?? []);
            rows.AddRange(RowBuilder.Build(symbol, day, minuteBars, history, symbols[symbol]));
        }

        if (command == "compare")
        {
            Comparison.Print(day, rows, await store.GetSavedRows(day, token));
            continue;
        }

        rows.RemoveAll(x => !gaps.Contains(x.UpdatedAt));
        var summary = $"{day:ddd yyyy-MM-dd}  {rows.Count:N0} rows for {rows.Select(x => x.Symbol).Distinct().Count():N0} stocks, " +
                      $"{gaps.Count} missing minutes";
        if (rows.Count == 0)
            Console.WriteLine($"{summary}: Alpaca returned nothing for them");
        else if (write)
            Console.WriteLine($"{summary}: saved {await store.Insert(rows, token):N0}");
        else
            Console.WriteLine($"{summary}: not saved (add --write to save)");
    }

    Console.WriteLine($"Done, using {alpaca.Requests:N0} Alpaca requests.");
    return 0;
}

static DateTime ParseDate(string text) =>
    DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
        ? date
        : throw new BackfillException($"'{text}' is not a date in the form 2026-12-31.");

static string Describe(HashSet<DateTime> gaps) =>
    gaps.Count == 0 ? "" : $"  (between {gaps.Min():HH:mm} and {gaps.Max():HH:mm})";

internal record Settings(string ConnectionString, string? KeyId, string? SecretKey, Uri BaseUrl, bool IsTest)
{
    public static Settings Load()
    {
        // Test runs point at a scratch database and a local stand-in for Alpaca.
        var testDatabase = Environment.GetEnvironmentVariable("BACKFILL_TEST_DATABASE");
        var testUrl = Environment.GetEnvironmentVariable("BACKFILL_TEST_URL");
        if (testDatabase != null && testUrl != null)
            return new Settings(testDatabase, "test", "test", new Uri(testUrl), true);

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "MarketTrader", "MarketTrader.sln")))
            root = root.Parent;
        if (root is null)
            throw new BackfillException("Run this from inside the market-trader folder.");

        var service = Read(Path.Combine(root.FullName, "MarketTrader", "appsettings.Development.json"));
        var keys = Read(Path.Combine(root.FullName, "MarketTrader.Backfill", "alpaca.local.json"));
        var connection = Value(service, "Postgres", "ConnectionString")
                         ?? throw new BackfillException("No database connection was found in MarketTrader/appsettings.Development.json.");
        return new Settings(connection, Value(keys, "KeyId"), Value(keys, "SecretKey"), new Uri("https://data.alpaca.markets/"), false);
    }

    public HttpClient CreateAlpacaHttpClient()
    {
        if (string.IsNullOrWhiteSpace(KeyId) || string.IsNullOrWhiteSpace(SecretKey))
            throw new BackfillException("Add your Alpaca KeyId and SecretKey to MarketTrader.Backfill/alpaca.local.json first.");

        var http = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
        {
            BaseAddress = BaseUrl,
            Timeout = TimeSpan.FromSeconds(60)
        };
        http.DefaultRequestHeaders.Add("APCA-API-KEY-ID", KeyId.Trim());
        http.DefaultRequestHeaders.Add("APCA-API-SECRET-KEY", SecretKey.Trim());
        return http;
    }

    private static JsonElement? Read(string path) =>
        File.Exists(path)
            ? JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }).RootElement
            : null;

    private static string? Value(JsonElement? element, params string[] path)
    {
        foreach (var name in path)
            element = element is { ValueKind: JsonValueKind.Object } parent && parent.TryGetProperty(name, out var child) ? child : null;
        return element?.GetString();
    }
}
