using MarketTrader.Common.Helpers;
using Npgsql;
using NpgsqlTypes;

namespace MarketTrader.Backfill;

/// <summary>Reads coverage from, and adds missing rows to, the stock_history table.</summary>
public class StockHistoryStore(NpgsqlDataSource dataSource)
{
    // A minute counts as covered when the three minutes around it hold at least this share of the usual
    // number of stocks. The service saves about once a minute, so a normal window holds two or three times it.
    private const double CoveredShare = 0.25;

    /// <summary>Row counts for each minute (Central time) of each day that has any data.</summary>
    public async Task<Dictionary<DateTime, int>> GetMinuteCounts(DateTime from, DateTime to, CancellationToken token)
    {
        await using var command = Command(
            "SELECT date_trunc('minute', updated_at AT TIME ZONE 'America/Chicago'), count(*)::int " +
            "FROM stock_history WHERE updated_at >= $1 AND updated_at < $2 GROUP BY 1", from, to.AddDays(1));
        await using var reader = await command.ExecuteReaderAsync(token);

        var counts = new Dictionary<DateTime, int>();
        while (await reader.ReadAsync(token))
            counts[reader.GetDateTime(0)] = reader.GetInt32(1);
        return counts;
    }

    /// <summary>Row times (ends of minutes) on a trading day around which the service saved nothing.</summary>
    public static HashSet<DateTime> FindGaps(DateTime day, IReadOnlyDictionary<DateTime, int> counts, int usualSymbols)
    {
        var gaps = new HashSet<DateTime>();
        var last = day.Date + MarketCalendar.GetStopTime(day);
        for (var time = day.Date + RowBuilder.MarketOpen.Add(TimeSpan.FromMinutes(1)); time <= last; time = time.AddMinutes(1))
        {
            var nearby = Enumerable.Range(-1, 3).Sum(x => counts.GetValueOrDefault(time.AddMinutes(x)));
            if (nearby < usualSymbols * CoveredShare)
                gaps.Add(time);
        }

        return gaps;
    }

    /// <summary>The last saved market cap for every stock saved on the given day.</summary>
    public async Task<Dictionary<string, MarketCapSample?>> GetSymbols(DateTime day, CancellationToken token)
    {
        await using var command = Command(
            "SELECT DISTINCT ON (symbol) symbol, market_cap, last_trade_price::float8 FROM stock_history " +
            "WHERE updated_at >= $1 AND updated_at < $2 ORDER BY symbol, updated_at DESC", day, day.AddDays(1));
        await using var reader = await command.ExecuteReaderAsync(token);

        var symbols = new Dictionary<string, MarketCapSample?>();
        while (await reader.ReadAsync(token))
            symbols[reader.GetString(0)] = reader.IsDBNull(1) || reader.IsDBNull(2)
                ? null
                : new MarketCapSample(day, reader.GetDouble(1), reader.GetDouble(2));
        return symbols;
    }

    /// <summary>The last row the service itself saved for each stock in each minute of a day.</summary>
    public async Task<Dictionary<(string Symbol, DateTime Minute), Row>> GetSavedRows(DateTime day, CancellationToken token)
    {
        await using var command = Command(
            "SELECT symbol, updated_at AT TIME ZONE 'America/Chicago', open, high, low, volume, average_volume, " +
            "high_52_weeks, low_52_weeks, market_cap, last_trade_price, previous_close FROM stock_history " +
            "WHERE updated_at >= $1 AND updated_at < $2 AND ask_size IS NOT NULL AND open IS NOT NULL " +
            "AND high IS NOT NULL AND low IS NOT NULL AND volume IS NOT NULL AND last_trade_price IS NOT NULL " +
            "ORDER BY updated_at", day + RowBuilder.MarketOpen, day.AddDays(1));
        await using var reader = await command.ExecuteReaderAsync(token);

        var rows = new Dictionary<(string, DateTime), Row>();
        while (await reader.ReadAsync(token))
        {
            var time = reader.GetDateTime(1);
            var minute = new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, 0);
            decimal? Money(int i) => reader.IsDBNull(i) ? null : reader.GetDecimal(i);
            double? Number(int i) => reader.IsDBNull(i) ? null : reader.GetDouble(i);
            rows[(reader.GetString(0), minute)] = new Row(reader.GetString(0), time, reader.GetDecimal(2),
                reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDecimal(5), Number(6), Money(7), Money(8),
                Number(9), reader.GetDecimal(10), Money(11));
        }

        return rows;
    }

    /// <summary>
    /// Adds rows in one transaction and returns how many were new. Existing rows are never changed.
    /// Bid and ask sizes are left empty, which is what marks a row as backfilled.
    /// </summary>
    public async Task<int> Insert(IEnumerable<Row> rows, CancellationToken token)
    {
        await using var connection = await dataSource.OpenConnectionAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);

        const string columns = "symbol, open, high, low, volume, average_volume, high_52_weeks, low_52_weeks, " +
                               "market_cap, ask_price, bid_price, last_trade_price, previous_close, updated_at";

        await using (var create = new NpgsqlCommand(
                         "CREATE TEMP TABLE backfill_rows (LIKE stock_history) ON COMMIT DROP", connection, transaction))
            await create.ExecuteNonQueryAsync(token);

        await using (var writer = await connection.BeginBinaryImportAsync(
                         $"COPY backfill_rows ({columns}) FROM STDIN (FORMAT BINARY)", token))
        {
            foreach (var row in rows)
            {
                await writer.StartRowAsync(token);
                await writer.WriteAsync(row.Symbol, NpgsqlDbType.Varchar, token);
                await Write(writer, row.Open, NpgsqlDbType.Numeric, token);
                await Write(writer, row.High, NpgsqlDbType.Numeric, token);
                await Write(writer, row.Low, NpgsqlDbType.Numeric, token);
                await Write(writer, row.Volume, NpgsqlDbType.Numeric, token);
                await Write(writer, row.AverageVolume, NpgsqlDbType.Double, token);
                await Write(writer, row.High52Weeks, NpgsqlDbType.Numeric, token);
                await Write(writer, row.Low52Weeks, NpgsqlDbType.Numeric, token);
                await Write(writer, row.MarketCap, NpgsqlDbType.Double, token);
                await Write(writer, row.LastPrice, NpgsqlDbType.Numeric, token);
                await Write(writer, row.LastPrice, NpgsqlDbType.Numeric, token);
                await Write(writer, row.LastPrice, NpgsqlDbType.Numeric, token);
                await Write(writer, row.PreviousClose, NpgsqlDbType.Numeric, token);
                await writer.WriteAsync(RowBuilder.ToUtc(row.UpdatedAt), NpgsqlDbType.TimestampTz, token);
            }

            await writer.CompleteAsync(token);
        }

        await using var insert = new NpgsqlCommand(
            $"INSERT INTO stock_history ({columns}) SELECT {columns} FROM backfill_rows ON CONFLICT DO NOTHING",
            connection, transaction) { CommandTimeout = 600 };
        var added = await insert.ExecuteNonQueryAsync(token);
        await transaction.CommitAsync(token);
        return added;
    }

    private static Task Write(NpgsqlBinaryImporter writer, decimal? value, NpgsqlDbType type, CancellationToken token) =>
        value is null ? writer.WriteNullAsync(token) : writer.WriteAsync(value.Value, type, token);

    private static Task Write(NpgsqlBinaryImporter writer, double? value, NpgsqlDbType type, CancellationToken token) =>
        value is null ? writer.WriteNullAsync(token) : writer.WriteAsync(value.Value, type, token);

    private NpgsqlCommand Command(string sql, DateTime fromCentral, DateTime toCentral)
    {
        var command = dataSource.CreateCommand(sql);
        command.CommandTimeout = 600;
        command.Parameters.Add(new NpgsqlParameter { Value = RowBuilder.ToUtc(fromCentral) });
        command.Parameters.Add(new NpgsqlParameter { Value = RowBuilder.ToUtc(toCentral) });
        return command;
    }
}
