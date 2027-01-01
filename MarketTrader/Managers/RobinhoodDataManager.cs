using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.Common.Helpers;
using MarketTrader.Common.Mappers;
using MarketTrader.Common.Services;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Helpers.MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers;

public class RobinhoodDataManager(RobinhoodService robinhoodService,
    IMemoryCache cacheHelper,
    IOptions<MarketTraderConfiguration> marketTraderConfiguration,
    PostgresService postgresService,
    TimeProvider timeProvider)
{
    private const int MinAverageVolume = 176000;
    private const int MaxUnsavedRows = 500000; // about two and a half hours of rounds
    private static readonly TimeSpan MissingStockRetryInterval = TimeSpan.FromMinutes(15);

    private readonly MarketTraderConfiguration _marketTraderConfiguration = marketTraderConfiguration.Value;
    private readonly Dictionary<string, DateTimeOffset> _retryMissingAt = [];
    private List<StockHistory> _unsavedRows = [];

    public async Task<List<Instrument>> GetAllInstrumentsAsync(CancellationToken cancellationToken)
    {
        const string cacheKey = "GetAllInstruments";

        if (cacheHelper.TryGetValue(cacheKey, out List<Instrument> cached))
            return cached;

        var all = await robinhoodService.GetInstrumentsAsync(cancellationToken);
        var instruments = all.Where(y =>
            y.Tradeable &&
            y.State == "active" &&
            y.Tradability == "tradable" &&
            y.Type != "etp" &&
            !string.IsNullOrWhiteSpace(y.Symbol)).ToList();

        // Don't remember an empty list, or the whole day would be skipped.
        if (instruments.Count > 0)
            cacheHelper.Set(cacheKey, instruments, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromDays(1) });

        return instruments;
    }

    /// <summary>
    /// Requests the symbols 100 at a time. If some requests keep failing, returns what the others gave,
    /// along with the symbols that got no answer.
    /// </summary>
    private async Task<(List<T> Items, HashSet<string> Unanswered)> GetInPagesAsync<T>(string description,
        List<string> symbols,
        Func<List<string>, Task<IEnumerable<T>>> request,
        CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var results = await Task.WhenAll(symbols.Chunk(pageSize).Select(async chunk =>
        {
            try
            {
                var items = await RetryHelper.ExecuteAsync(async () => (await request([.. chunk])).ToList(),
                    5000, cancellationToken, timeProvider: timeProvider);
                return (Chunk: chunk, Items: items, Error: null);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                return (Chunk: chunk, Items: new List<T>(), Error: ex.Message.Split('\n')[0].Trim());
            }
        }));

        var failed = results.Where(x => x.Error != null).ToList();
        if (failed.Count > 0)
            Log($"{failed.Count} of {results.Length} requests for {description} failed - {failed[0].Error}");

        return ([.. results.SelectMany(x => x.Items)], [.. failed.SelectMany(x => x.Chunk)]);
    }

    public async Task StartTrading(string token,
        List<Instrument> instruments,
        IEnumerable<Indicator> indicators,
        Dictionary<string, DailyStockInfo> dictStockInfo,
        HashSet<string> blackList,
        CancellationToken cancellationToken)
    {
        //Get related fundamentals and quotes
        var now = timeProvider.GetUtcNow();
        var symbols = instruments.Select(x => x.Symbol)
            .Except(blackList)
            .Where(x => !_retryMissingAt.TryGetValue(x, out var retryAt) || retryAt <= now)
            .ToList();
        var fundamentalsTask = GetInPagesAsync("stock details", symbols,
            x => robinhoodService.GetStockDetailsAsync(token, x, cancellationToken), cancellationToken);
        var quotesTask = GetInPagesAsync<Quote>("quotes", symbols,
            async x => (await robinhoodService.GetQuotesAsync(token, x, cancellationToken)).Where(y => !string.IsNullOrWhiteSpace(y?.Symbol)), cancellationToken);

        await Task.WhenAll(fundamentalsTask, quotesTask);

        //Create lookups for faster access - O(1) instead of O(n) for joins
        var (fundamentals, unansweredFundamentals) = fundamentalsTask.Result;
        var (quotes, unansweredQuotes) = quotesTask.Result;
        var fundamentalsLookup = fundamentals.DistinctBy(x => x.Instrument).ToDictionary(x => x.Instrument, x => x);
        var quotesLookup = quotes.DistinctBy(x => x.Symbol).ToDictionary(x => x.Symbol, x => x);
        //var indicatorsLookup = indicators.ToDictionary(x => x.Symbol, x => x);etrkjdgf,kjkj

        //Join and parse details into one object to store in postgresql.
        var stocksWithDetails = new List<(Instrument Stock, StockHistory StockDetails, Indicator Indicators)>(instruments.Count);
        var requested = symbols.ToHashSet();

        foreach (var instrument in instruments.Where(x => requested.Contains(x.Symbol)))
        {
            var hasFundamental = fundamentalsLookup.TryGetValue(instrument.Url, out var fundamental);

            //Thinly traded stocks are left out for the rest of the day
            if (fundamental?.AverageVolume <= MinAverageVolume)
            {
                blackList.Add(instrument.Symbol);
                continue;
            }

            if (!hasFundamental || fundamental.AverageVolume == null || !quotesLookup.TryGetValue(instrument.Symbol, out var quote))
            {
                //Robinhood answered without this stock, so ask again later. If the request itself failed, ask again next round.
                if (!unansweredFundamentals.Contains(instrument.Symbol) && !unansweredQuotes.Contains(instrument.Symbol))
                    _retryMissingAt[instrument.Symbol] = now + MissingStockRetryInterval;
                continue;
            }

            _retryMissingAt.Remove(instrument.Symbol);

            var stockHistory = StockHistoryMapper.ToStockHistory(fundamental, quote);
            //indicatorsLookup.TryGetValue(instrument.Symbol, out var indicator);

            stocksWithDetails.Add((instrument, stockHistory, null));//indicator
        }

        foreach (var x in stocksWithDetails)
        {
            try
            {
                // Single dictionary lookup - store reference for reuse
                if (!dictStockInfo.TryGetValue(x.Stock.Symbol, out var stockInfo))
                {
                    stockInfo = new DailyStockInfo
                    {
                        PriceChangedPercentQueue = new FixedSizedQueue<double>(_marketTraderConfiguration.QueueLimit),
                        PriceChangedQueue = new FixedSizedQueue<double>(_marketTraderConfiguration.QueueLimit),
                        VolumeChangedQueue = new FixedSizedQueue<float>(_marketTraderConfiguration.QueueLimit),
                        PvQueue = new ConcurrentQueue<float>(),
                        VolumeChangedPercentages = []
                    };
                    dictStockInfo[x.Stock.Symbol] = stockInfo;
                }

                bool checkIfBuy = true;

                //Skip buying on first run through
                if (stockInfo.PrevPrice == 0)
                    checkIfBuy = false;

                var secondsElapsed = 0.0;

                //Skip stocks that haven't updated
                if (x.StockDetails.UpdatedAt > stockInfo.LastUpdatedTime &&
                    x.StockDetails.UpdatedAt.TimeOfDay > new TimeSpan(13, 30, 0) &&
                    x.StockDetails.UpdatedAt.TimeOfDay < new TimeSpan(21, 0, 0))
                {
                    secondsElapsed = (x.StockDetails.UpdatedAt - stockInfo.LastUpdatedTime).TotalSeconds;
                    stockInfo.LastUpdatedTime = x.StockDetails.UpdatedAt;
                    stockInfo.IsUpdated = true;
                }
                else
                {
                    stockInfo.IsUpdated = false;
                    continue;
                }

                if (x.Indicators == null)
                    continue;

                //The calculations below don't need exact amounts
                var volume = (float)x.StockDetails.Volume;
                var open = (float?)x.StockDetails.Open;
                var previousClose = (float)x.StockDetails.PreviousClose;
                var bidPrice = (float)x.StockDetails.BidPrice;
                var askPrice = (float)x.StockDetails.AskPrice;

                //price calculations
                //var priceChange = x.StockDetails.bid_price - dictStockInfo[x.Stock.symbol].PrevPrice;
                //var priceVelocity = priceChange / secondsElapsed;
                //var priceChangedOverAvg = priceVelocity / (double)x.Avgs.AvgPriceChangePerSecond;

                //if (dictStockInfo[x.Stock.symbol].PrevPriceChangedOverAvg == 0)
                //    checkIfBuy = false;

                //var priceChangeOverAvgChange = priceChangedOverAvg - dictStockInfo[x.Stock.symbol].PrevPriceChangedOverAvg;
                //var priceAcceleration = priceChangeOverAvgChange / secondsElapsed; 

                //dictStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue(priceChange);
                //var cumPriceVelocity = dictStockInfo[x.Stock.symbol].PriceChangedQueue.Sum() / secondsElapsed;
                //var cumPriceChangedOverAvg = cumPriceVelocity / (double)x.Avgs.AvgPriceChangePerSecond;

                //if (dictStockInfo[x.Stock.symbol].PrevCumPriceChangedOverAvg == 0)
                //    checkIfBuy = false;

                //var cumPriceChangeOverAvgChange = cumPriceChangedOverAvg - dictStockInfo[x.Stock.symbol].PrevCumPriceChangedOverAvg;
                //var cumPriceAcceleration = cumPriceChangeOverAvgChange / secondsElapsed;

                //volume calculations
                var volumeChange = volume - stockInfo.PrevVolume;
                var volumeVelocity = volumeChange / (float)secondsElapsed;
                var volumeChangedOverAvg = volumeVelocity / x.Indicators.FiveAvgVolVel;

                stockInfo.VolumeChangedQueue.Enqueue(volumeChange);
                var cumVolumeVelocity = stockInfo.VolumeChangedQueue.Sum() / (float)secondsElapsed;
                var cumVolumeChangedOverAvg = cumVolumeVelocity / x.Indicators.FiveAvgVolVel;

                if (stockInfo.PrevCumVolumeChangedOverAvg == 0)
                    checkIfBuy = false;

                var cumVolumeChangeOverAvgChange = cumVolumeChangedOverAvg - stockInfo.PrevCumVolumeChangedOverAvg;
                var cumVolumeAcceleration = cumVolumeChangeOverAvgChange / (float)secondsElapsed;

                //Calcuate PricePercentIncreaseAtOpen
                var pricePercentIncreaseAtOpen = open == 0
                    ? 0
                    : (1 - (previousClose / open)) * 100;

                //Calculate VWAP
                stockInfo.PvQueue.Enqueue(bidPrice * volumeChange);
                var vwap = volume == 0 ? 0 : stockInfo.PvQueue.Sum() / volume;
                var vwapDiff = vwap == 0 ? 0 : (bidPrice - vwap) / vwap;

                //Calculate RSI
                var dayPriceChange = bidPrice - previousClose;
                var fourteenAvgGain = (x.Indicators.FourteenAvgGain * 13 + dayPriceChange) / 14;
                var fourteenAvgLoss = (x.Indicators.FourteenAvgLoss * 13 + dayPriceChange) / 14;
                var rsi = fourteenAvgLoss == 0
                    ? 0
                    : 100 - (100 / (1 + (fourteenAvgGain / fourteenAvgLoss)));

                //Calculate Eight EMA
                var multiplier = (2 / (8 + 1));
                var eightEma = bidPrice * multiplier + x.Indicators.EightEma * (1 - multiplier);

                var eightEmaDiff = eightEma == 0
                ? 0
                : (bidPrice - eightEma) / eightEma;

                if (stockInfo.BuyPrice > 0 &&
                    (stockInfo.BuyPrice > askPrice * (float)1.02 &&
                     stockInfo.GracePeriod > _marketTraderConfiguration.GracePeriod ||
                     askPrice > stockInfo.BuyPrice * (float)1.05))
                {
                    // //Sell
                    // //double sellPrice = Math.Round(x.StockDetails.ask_price - (x.StockDetails.ask_price * .0025), 2, MidpointRounding.AwayFromZero);
                    // double gains =
                    //     Math.Round((stockInfo.BuyPrice / x.StockDetails.ask_price - 1) * -1,
                    //         2, MidpointRounding.AwayFromZero);
                    // //robinhoodData.Order(token, x.Stock.symbol, "sell", sellPrice.ToString(), x.StockDetails.instrument, stockInfo.BuyQuantity);
                    // LogHelper.WriteToFile(
                    //     $"{x.Stock.symbol} | {stockInfo.BuyPrice} | {gains}% | {stockInfo.BuyDate} | {DateTime.Now}");
                    // stockInfo.BuyPrice = 0;
                    // stockInfo.GracePeriod = 0;
                    // stockInfo.BuyQuantity = 0;
                }
                else
                {
                    // Only log for specific symbol when debugging - consider removing in production
#if DEBUG
                    if (x.Stock.Symbol == "TLRY")
                        LogHelper.WriteToFile($"symbol {x.Stock.Symbol} | s {secondsElapsed} | rsi {rsi} | 8emadiff {eightEmaDiff} | cumVolAcc {cumVolumeAcceleration} " +
                            $"| priceIncreaseAtOpen {pricePercentIncreaseAtOpen} | vwapdiff {vwapDiff}");
#endif

                    if (stockInfo.BuyPrice == 0 &&
                        stockInfo.LastUpdatedTime.TimeOfDay <= _marketTraderConfiguration.BuyEndTime &&
                        stockInfo.LastUpdatedTime.TimeOfDay >= _marketTraderConfiguration.BuyStartTime &&
                        secondsElapsed > 15 &&
                        (rsi < 32 || rsi > 62) &&
                        eightEmaDiff > (float).62 &&
                        cumVolumeAcceleration > (float)3.4 &&
                        pricePercentIncreaseAtOpen > .7 &&
                        vwapDiff > (float).15)
                    {
                        //Buy
                        stockInfo.BuyPrice = Math.Round(bidPrice * (float)1.05, 2,
                            MidpointRounding.AwayFromZero);
                        stockInfo.BuyDate = DateTime.Now;
                        stockInfo.BuyQuantity =
                            (int)Math.Floor(_marketTraderConfiguration.MaxBet / stockInfo.BuyPrice);

                        //Order order = robinhoodData.Order(token, x.Stock.symbol, "buy", dictStockInfo[x.Stock.symbol].BuyPrice.ToString(), x.StockDetails.instrument, dictStockInfo[x.Stock.symbol].BuyQuantity);

                        //int attempts = 0;
                        //while (!order.average_price.HasValue && attempts < 10)
                        //{
                        //    Task.Delay(1000).Wait();

                        //    order = robinhoodData.GetOrder(token, order.id);
                        //    attempts++;
                        //}

                        //dictStockInfo[x.Stock.symbol].BuyPrice = order.average_price.Value;

                        //LogHelper.WriteToFile($"Symbol {x.Stock.symbol} |  TimeOfDay {stockInfo.LastUpdatedTime.TimeOfDay} | Seconds Elapsed {secondsElapsed} | " +
                        //    $"Volume Change {volumeChange} | Price Velocity {priceVelocity} | Cumulative Price Velocity {cumPriceVelocity} | Cumulative Volume Changed Over Average {cumVolumeChangedOverAvg} | " +
                        //    $"Cumulative Volume Acceleration {cumVolumeAcceleration} | Price Acceleration {priceAcceleration}  | Cumulative Price Acceleration {cumPriceAcceleration}");
                        LogHelper.WriteToFile(
                            $"{x.Stock.Symbol} | {stockInfo.BuyPrice} | {bidPrice} | {askPrice} | {stockInfo.BuyDate}");
                    }

                    if (stockInfo.BuyPrice > 0)
                        stockInfo.GracePeriod++;
                }

                //Track previous
                stockInfo.PrevPrice = bidPrice;
                stockInfo.PrevVolume = volume;
                //stockInfo.PrevPriceChangedOverAvg = priceChangedOverAvg;
                //stockInfo.PrevCumPriceChangedOverAvg = cumPriceChangedOverAvg;
                stockInfo.PrevCumVolumeChangedOverAvg = cumVolumeChangedOverAvg;
            }
            catch (Exception ex)
            {
                LogHelper.WriteToFile($"{x.Stock.Symbol} failed. {ex.Message}{Environment.NewLine}{ex.StackTrace}");
            }
        }

        //Rows that couldn't be saved earlier go first
        var rows = _unsavedRows
            .Concat(stocksWithDetails
                .Where(x => dictStockInfo.TryGetValue(x.Stock.Symbol, out var info) && info.IsUpdated)
                .Select(x => x.StockDetails))
            .ToList();

        if (rows.Count > 0)
            _unsavedRows = await SaveAsync(rows, cancellationToken);

        if (_unsavedRows.Count > MaxUnsavedRows)
        {
            var excess = _unsavedRows.Count - MaxUnsavedRows;
            Log($"Too many unsaved rows. Dropping the oldest {excess}.");
            _unsavedRows.RemoveRange(0, excess);
        }
    }

    /// <summary>
    /// Saves the rows and returns any to try again next round. When the database refuses a value, splits the rows
    /// until the bad one is alone, so only that one is lost.
    /// </summary>
    private async Task<List<StockHistory>> SaveAsync(List<StockHistory> rows, CancellationToken cancellationToken)
    {
        try
        {
            await postgresService.BulkInsert(rows, "stock_history", cancellationToken);
            return [];
        }
        catch (Exception ex) when (IsBadValue(ex))
        {
            if (rows.Count == 1)
            {
                Log($"{rows[0].Symbol} at {rows[0].UpdatedAt:u} can't be saved - {ex.Message}");
                return [];
            }

            var half = rows.Count / 2;
            var unsaved = await SaveAsync(rows.GetRange(0, half), cancellationToken);
            unsaved.AddRange(await SaveAsync(rows.GetRange(half, rows.Count - half), cancellationToken));
            return unsaved;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            Log($"Saving {rows.Count} rows failed. Trying again next round - {ex.Message}");
            return rows;
        }
    }

    //PostgreSQL error classes 22 (bad data) and 23 (broken table rule), or a number too big to send
    private static bool IsBadValue(Exception ex) =>
        ex is OverflowException or PostgresException { SqlState: ['2', '2' or '3', ..] };

    private void Log(string message) => LogHelper.WriteToFile($"{timeProvider.GetLocalNow():yyyy-MM-dd HH:mm:ss} {message}");
}