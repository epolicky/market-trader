namespace MarketTrader.Backfill;

/// <summary>Shows how closely rows built from Alpaca match the ones the service saved.</summary>
public static class Comparison
{
    public static void Print(DateTime day, IReadOnlyCollection<Row> built, IReadOnlyDictionary<(string, DateTime), Row> saved)
    {
        // The service's row at 9:01:05 is closest to the bar that ended at 9:01:00.
        var pairs = built.Where(x => saved.ContainsKey((x.Symbol, x.UpdatedAt)))
            .Select(x => (Built: x, Saved: saved[(x.Symbol, x.UpdatedAt)])).ToList();

        Console.WriteLine($"{day:ddd yyyy-MM-dd}  built {built.Count:N0} rows, saved minutes {saved.Count:N0}, matched {pairs.Count:N0}");
        if (pairs.Count == 0)
            return;

        Console.WriteLine($"{"",-18}{"typical diff",14}{"90% within",14}{"compared",12}");
        Line("Last price", x => (double)x.LastPrice);
        Line("Open", x => (double)x.Open);
        Line("High", x => (double)x.High);
        Line("Low", x => (double)x.Low);
        Line("Volume", x => (double)x.Volume);
        Line("Previous close", x => (double?)x.PreviousClose);
        Line("Average volume", x => x.AverageVolume);
        Line("52-week high", x => (double?)x.High52Weeks);
        Line("52-week low", x => (double?)x.Low52Weeks);
        Line("Market cap", x => x.MarketCap);

        void Line(string name, Func<Row, double?> value)
        {
            var differences = pairs.Select(x => (Built: value(x.Built), Saved: value(x.Saved)))
                .Where(x => x.Built.HasValue && x.Saved is > 0)
                .Select(x => Math.Abs(x.Built!.Value - x.Saved!.Value) / x.Saved.Value)
                .Order().ToList();
            Console.WriteLine(differences.Count == 0
                ? $"{name,-18}{"-",14}{"-",14}{0,12}"
                : $"{name,-18}{differences[differences.Count / 2],14:P2}{differences[(int)(differences.Count * 0.9)],14:P2}{differences.Count,12:N0}");
        }
    }
}
