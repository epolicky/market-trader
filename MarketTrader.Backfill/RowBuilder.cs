using MarketTrader.Common.Helpers;

namespace MarketTrader.Backfill;

public record Row(string Symbol, DateTime UpdatedAt, decimal Open, decimal High, decimal Low, decimal Volume,
    double? AverageVolume, decimal? High52Weeks, decimal? Low52Weeks, double? MarketCap, decimal LastPrice,
    decimal? PreviousClose);

/// <summary>A saved market cap and the price it was based on.</summary>
public record MarketCapSample(DateTime Date, double MarketCap, double Price);

/// <summary>Turns Alpaca bars into the running daily totals that the service saves each minute.</summary>
public static class RowBuilder
{
    private const int AverageVolumeDays = 10; // Matches Robinhood's average_volume

    public static readonly TimeSpan MarketOpen = new(8, 30, 0);
    private static readonly TimeZoneInfo Central = TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time");

    public static DateTime ToCentral(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Central);

    public static DateTime ToUtc(DateTime central) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(central, DateTimeKind.Unspecified), Central);

    /// <summary>
    /// Builds one row per traded minute, stamped with the end of that minute (Central time).
    /// </summary>
    public static List<Row> Build(string symbol, DateTime day, IEnumerable<Bar> minuteBars, DailyHistory history,
        MarketCapSample? marketCap)
    {
        var rows = new List<Row>();
        var stats = history.StatsBefore(day);
        var shares = marketCap is { Price: > 0 }
            ? marketCap.MarketCap / marketCap.Price * (double)history.ShareRatio(marketCap.Date, day)
            : (double?)null;

        decimal? open = null;
        decimal high = 0, low = 0, volume = 0;

        foreach (var bar in minuteBars.OrderBy(x => x.Time))
        {
            var time = ToCentral(bar.Time);
            if (time.Date != day.Date)
                continue;

            // Robinhood's volume includes trades from before the open; its open, high and low do not.
            volume += bar.Volume;
            var endOfMinute = time.AddMinutes(1);
            if (time.TimeOfDay < MarketOpen)
                continue;
            if (endOfMinute.TimeOfDay > MarketCalendar.GetStopTime(day))
                break;

            high = open is null ? bar.High : Math.Max(high, bar.High);
            low = open is null ? bar.Low : Math.Min(low, bar.Low);
            open ??= bar.Open;

            rows.Add(new Row(symbol, endOfMinute, open.Value, high, low, volume, stats.AverageVolume,
                stats.High is null ? null : Math.Max(stats.High.Value, high),
                stats.Low is null ? null : Math.Min(stats.Low.Value, low),
                shares * (double)bar.Close, bar.Close, stats.PreviousClose));
        }

        return rows;
    }

    public record DailyStats(decimal? PreviousClose, double? AverageVolume, decimal? High, decimal? Low);

    /// <summary>
    /// A stock's daily bars, able to show earlier days on the share basis of any given day, so that
    /// splits that happened after that day do not distort it.
    /// </summary>
    public class DailyHistory
    {
        // SplitFactor is the raw price divided by the split-adjusted price
        private readonly List<(DateTime Date, Bar Raw, decimal SplitFactor)> _days;

        public DailyHistory(IEnumerable<Bar> raw, IEnumerable<Bar> splitAdjusted)
        {
            // Daily bars are stamped midnight New York time, which is the same date in UTC but not in Central time.
            var adjusted = splitAdjusted.ToDictionary(x => x.Time.Date);
            _days = raw.Select(x => (x.Time.Date, Raw: x))
                .Select(x => (x.Date, x.Raw, adjusted.TryGetValue(x.Date, out var a) && a.Close > 0 && x.Raw.Close > 0
                    ? x.Raw.Close / a.Close
                    : 1m))
                .OrderBy(x => x.Date)
                .ToList();
        }

        public DailyStats StatsBefore(DateTime day)
        {
            var basis = FactorOn(day);
            var year = _days.Where(x => x.Date < day.Date && x.Date >= day.Date.AddYears(-1)).ToList();
            if (year.Count == 0)
                return new DailyStats(null, null, null, null);

            decimal Price(decimal price, decimal factor) => price / factor * basis;
            var recent = year.TakeLast(AverageVolumeDays).ToList();
            return new DailyStats(
                Price(year[^1].Raw.Close, year[^1].SplitFactor),
                (double)recent.Average(x => x.Raw.Volume * x.SplitFactor / basis),
                year.Max(x => Price(x.Raw.High, x.SplitFactor)),
                year.Min(x => Price(x.Raw.Low, x.SplitFactor)));
        }

        /// <summary>How many shares on <paramref name="to"/> each share on <paramref name="from"/> became.</summary>
        public decimal ShareRatio(DateTime from, DateTime to) => FactorOn(from) / FactorOn(to);

        private decimal FactorOn(DateTime day)
        {
            if (_days.Count == 0)
                return 1;
            var index = _days.FindLastIndex(x => x.Date <= day.Date);
            return _days[Math.Max(index, 0)].SplitFactor;
        }
    }
}
