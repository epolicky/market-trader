using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.Extensions;
using MarketTrader.Common.Helpers;
using Npgsql;
using NpgsqlTypes;
using System.Data;
using System.Reflection;
using System.Text.Json.Serialization;

namespace MarketTrader.Common.Services;

public class PostgresService
{
    private readonly NpgsqlDataSource _npgsqlDataSource;

    public PostgresService(NpgsqlDataSource npgsqlDataSource)
    {
        _npgsqlDataSource = npgsqlDataSource;
    }

    //public async Task BulkInsert(List<StockHistory> list, string tableName)
    //{
    //    //TODO: Make dynamic
    //    string query = "INSERT INTO stockhistory(symbol,open,high,low,volume,average_volume,high_52_weeks,low_52_weeks,market_cap,ask_price,ask_size," +
    //        "bid_price,bid_size,last_trade_price,previous_close,updated_at) VALUES ";

    //    var values = new List<string>();
    //    foreach (var x in list)
    //    {
    //        var open = x.open != null ? x.open.ToString() : "NULL";
    //        var high = x.high != null ? x.high.ToString() : "NULL";
    //        var low = x.low != null ? x.low.ToString() : "NULL";
    //        var average_volume = x.average_volume != null ? x.average_volume.ToString() : "NULL";
    //        var high_52_weeks = x.high_52_weeks != null ? x.high_52_weeks.ToString() : "NULL";
    //        var low_52_weeks = x.low_52_weeks != null ? x.low_52_weeks.ToString() : "NULL";
    //        var market_cap = x.market_cap != null ? x.market_cap.ToString() : "NULL";

    //        values.Add($"('{x.symbol}',{open},{high},{low},{x.volume},{average_volume},{high_52_weeks},{low_52_weeks},{market_cap}," +
    //    $"{x.ask_price},{x.ask_size},{x.bid_price},{x.bid_size},{x.last_trade_price},{x.previous_close},'{x.updated_at}')");
    //    }


    //    query += string.Join(",", values);

    //    using var con = await _npgsqlDataSource.OpenConnectionAsync();
    //    using var cmd = con.CreateCommand();
    //    cmd.CommandText = query;
    //    cmd.CommandType = CommandType.Text;
    //    cmd.ExecuteNonQuery();
    //}

    // Virtual so the unit tests can replace it and never need a database.
    public virtual async Task BulkInsert<T>(List<T> entities,
        string tableName,
        CancellationToken cancellationToken)
    {
        var properties = typeof(T).GetProperties();
        var columns = properties.Select(x => x.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? x.Name);
        var columnList = string.Join(", ", columns);
        await using var con = await _npgsqlDataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await con.BeginTransactionAsync(cancellationToken);

        // COPY can't skip rows that are already saved, so load a temporary table and insert from there.
        await Run($"CREATE TEMP TABLE bulk_insert (LIKE {tableName} INCLUDING DEFAULTS) ON COMMIT DROP");

        await using (var writer = await con.BeginBinaryImportAsync($"COPY bulk_insert ({columnList}) FROM STDIN (FORMAT BINARY)", cancellationToken))
        {
            foreach (var listItem in entities)
                await WriteRow(writer, properties, listItem, cancellationToken);
            await writer.CompleteAsync(cancellationToken);
        }

        await Run($"INSERT INTO {tableName} ({columnList}) SELECT {columnList} FROM bulk_insert ON CONFLICT DO NOTHING");
        await transaction.CommitAsync(cancellationToken);

        async Task Run(string sql)
        {
            await using var command = new NpgsqlCommand(sql, con, transaction);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task WriteRow<T>(NpgsqlBinaryImporter writer,
        PropertyInfo[] properties,
        T listItem,
        CancellationToken cancellationToken)
    {
        writer.StartRow();

        foreach (var property in properties)
            await WriteValue(writer, property, listItem, cancellationToken);
    }

    private async Task WriteValue<T>(NpgsqlBinaryImporter writer,
        PropertyInfo property,
        T listItem,
        CancellationToken cancellationToken)
    {
        var underlyingType = Nullable.GetUnderlyingType(property.PropertyType);
        var propertyType = underlyingType ?? property.PropertyType;

        var npgsqlDbType = GetNpgsqlDbType(propertyType.Name);
        var value = property.GetValue(listItem);

        if (value is null)
            await writer.WriteNullAsync(cancellationToken);
        else
            await writer.WriteAsync(value, npgsqlDbType, cancellationToken);
    }

    private NpgsqlDbType GetNpgsqlDbType(string propertyName)
    {
        return propertyName switch
        {
            "String" => NpgsqlTypes.NpgsqlDbType.Varchar,
            "Boolean" => NpgsqlTypes.NpgsqlDbType.Boolean,
            "Single" => NpgsqlTypes.NpgsqlDbType.Numeric,
            "Decimal" => NpgsqlTypes.NpgsqlDbType.Numeric,
            "Double" => NpgsqlTypes.NpgsqlDbType.Double,
            "Int32" => NpgsqlTypes.NpgsqlDbType.Integer,
            "DateTime" => NpgsqlTypes.NpgsqlDbType.TimestampTz,
            _ => throw new Exception($"No NpgsqlDbType for propertyname {propertyName}"),
        };
    }

    public async Task Execute(string query)
    {
        using var con = await _npgsqlDataSource.OpenConnectionAsync();
        using var command = new NpgsqlCommand(query, con);
        await command.ExecuteNonQueryAsync();
    }
    //public List<DataModels.MarketTrader.Avgs> GetAvgs()
    //{
    //    try
    //    {
    //        var avgs = new List<DataModels.MarketTrader.Avgs>();
    //        using var con = new NpgsqlConnection(SettingsHelper.PostgreSqlConSting);
    //        var fiveDaysAgo = SubtractBusinessDays(DateTime.Today, 5).ToString("yyyy-MM-dd");
    //        var today = DateTime.Today.ToString("yyyy-MM-dd");
    //        con.Open();

    //        var sql = "SELECT FDDT1.symbol, ABS(AVG(PriceChangePerSecond)) As AvgPriceChangePerSecond, ABS(AVG(VolumeChangePerSecond)) As AvgVolumeChangePerSecond " + 
    //                    "FROM(SELECT FDD.symbol, (FDD.bid_price - FDD.LastPrice) / NULLIF(DATEDIFF('ss', FDD.LastUpdatedAt, FDD.updated_at), 0) As PriceChangePerSecond, (FDD.volume - LastVolume) / NULLIF(DATEDIFF('ss', FDD.LastUpdatedAt, FDD.updated_at), 0) As VolumeChangePerSecond " +
    //                    $"FROM(SELECT SH.symbol, SH.bid_price, SH.volume, SH.updated_at, LAG(SH.bid_price) OVER w AS LastPrice, LAG(SH.volume) OVER w AS LastVolume, LAG(SH.updated_at) OVER w AS LastUpdatedAt FROM stockhistory SH WHERE SH.updated_at between date('{fiveDaysAgo}') AND date('{today}') WINDOW w AS(PARTITION BY SH.symbol ORDER BY SH.updated_at ASC)) FDD) FDDT1 " +
    //                    "group by FDDT1.symbol";

    //        LogHelper.WriteToFile(sql);

    //        using var cmd = new NpgsqlCommand(sql, con);
    //        cmd.CommandTimeout = 1200;
    //        using var rdr = cmd.ExecuteReader();
    //        while (rdr.Read())
    //            avgs.Add(new DataModels.MarketTrader.Avgs(rdr));

    //        avgs = avgs.Where(x => x.AvgPriceChangePerSecond.HasValue && x.AvgVolumeChangePerSecond.HasValue).ToList();
    //        return avgs;
    //    }
    //    catch (Exception ex)
    //    {
    //        LogHelper.WriteToFile(ex.ToString());
    //        LogHelper.WriteToFile(ex.InnerException?.ToString());

    //        throw ex;
    //    }
    //}

    public async Task<List<MarketStats>> GetMarketStats(string startDate, string endDate)
    {
        try
        {
            var marketStats = new List<MarketStats>();
            using var con = await _npgsqlDataSource.OpenConnectionAsync();
            //var prevDay = SubtractBusinessDays(DateTime.Today, 1).ToString("yyyy-MM-dd");
            //var today = DateTime.Today.ToString("yyyy-MM-dd");
            con.Open();

            var sql = $"SELECT * FROM do_the_thing(date('{startDate}'), date('{endDate}'))";

            LogHelper.WriteToFile(sql);

            using var cmd = new NpgsqlCommand(sql, con);
            cmd.CommandTimeout = 1200;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                marketStats.Add(new DataModels.MarketTrader.MarketStats(rdr));

            return marketStats;
        }
        catch (Exception ex)
        {
            LogHelper.WriteToFile(ex.ToString());
            LogHelper.WriteToFile(ex.InnerException?.ToString());

            throw ex;
        }
    }

    public async Task<List<Indicator>> GetIndicators()
    {
        try
        {
            var indicators = new List<DataModels.MarketTrader.Indicator>();
            using var con = await _npgsqlDataSource.OpenConnectionAsync();
            var prevDay = DateTime.Today.SubtractBusinessDays(1).ToString("yyyy-MM-dd");
            //var today = DateTime.Today.ToString("yyyy-MM-dd");
            con.Open();

            var sql = "SELECT I.symbol, I.five_avg_price_vel, I.five_avg_vol_vel, I.fourteen_avg_gain, I.fourteen_avg_loss, I.eight_ema, I.twenty_ema " +
                      "FROM indicator I " +
                      $"WHERE I.day = date('{prevDay}')";

            LogHelper.WriteToFile(sql);

            using var cmd = new NpgsqlCommand(sql, con);
            cmd.CommandTimeout = 1200;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                indicators.Add(new DataModels.MarketTrader.Indicator(rdr));

            return indicators;
        }
        catch (Exception ex)
        {
            LogHelper.WriteToFile(ex.ToString());
            LogHelper.WriteToFile(ex.InnerException?.ToString());

            throw ex;
        }
    }
}
