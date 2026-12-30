using AutoMapper;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.Common.Helpers;
using MarketTrader.Common.Services;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Helpers.MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers;

public class RobinhoodDataManager(RobinhoodService robinhoodService,
    IMemoryCache cacheHelper,
    IMapper mapper,
    IOptions<MarketTraderConfiguration> marketTraderConfiguration,
    PostgresService postgresService)
{
    private readonly MarketTraderConfiguration _marketTraderConfiguration = marketTraderConfiguration.Value;

    public async Task<List<Instrument>> GetAllInstrumentsAsync(CancellationToken cancellationToken)
    {
        const string cacheKey = "GetAllInstruments";

        return await cacheHelper.GetOrCreateAsync(cacheKey, async x =>
        {
            x.SlidingExpiration = TimeSpan.FromDays(1);

            var instruments = await robinhoodService.GetInstrumentsAsync(cancellationToken);
            return instruments.Where(y =>
                y.Tradeable &&
                y.State == "active" &&
                y.Tradability == "tradable" &&
                y.Type != "etp" &&
                !string.IsNullOrWhiteSpace(y.Symbol)).ToList();
        });
    }

    private async Task<List<StockDetail>> GetAllFundamentalsAsync(string token,
        List<string> symbols,
        CancellationToken cancellationToken)
    {
        const int pageSize = 100;
        const int minAverageVolume = 176000;

        var chunks = symbols.Chunk(pageSize);

        var tasks = chunks.Select(async chunk =>
        {
            return await RetryHelper.ExecuteAsync(async () =>
            {
                var result = await robinhoodService.GetStockDetailsAsync(token, [.. chunk], cancellationToken);
                return result.Where(y => y.AverageVolume.HasValue && y.AverageVolume > minAverageVolume);
            }, 5000, cancellationToken);
        });

        var results = await Task.WhenAll(tasks);
        return [.. results.SelectMany(x => x)];
    }

    private async Task<List<Quote>> GetAllQuotesAsync(string token,
        List<string> symbols,
        CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var chunks = symbols.Chunk(pageSize);

        var tasks = chunks.Select(async chunk =>
        {
            return await RetryHelper.ExecuteAsync(async () =>
            {
                var result = await robinhoodService.GetQuotesAsync(token, [.. chunk], cancellationToken);
                return result.Where(y => !string.IsNullOrWhiteSpace(y?.Symbol));
            }, 5000, cancellationToken);
        });

        var results = await Task.WhenAll(tasks);
        return [.. results.SelectMany(x => x)];
    }

    public async Task StartTrading(string token,
        List<Instrument> instruments,
        IEnumerable<Indicator> indicators,
        Dictionary<string, DailyStockInfo> dictStockInfo,
        HashSet<string> blackList,
        CancellationToken cancellationToken)
    {
        //Get related fundamentals and quotes
        var symbols = instruments.Select(x => x.Symbol).Except(blackList).ToList();
        var fundamentalsTask = GetAllFundamentalsAsync(token, symbols, cancellationToken);
        var quotesTask = GetAllQuotesAsync(token, symbols, cancellationToken);

        await Task.WhenAll(fundamentalsTask, quotesTask);

        //Create lookups for faster access - O(1) instead of O(n) for joins
        var fundamentalsLookup = fundamentalsTask.Result.ToDictionary(x => x.Instrument, x => x);
        var quotesLookup = quotesTask.Result.ToDictionary(x => x.Symbol, x => x);
        //var indicatorsLookup = indicators.ToDictionary(x => x.Symbol, x => x);etrkjdgf,kjkj

        //Join and parse details into one object to store in postgresql.
        var stocksWithDetails = new List<(Instrument Stock, StockHistory StockDetails, Indicator Indicators)>(instruments.Count);
        var processedSymbols = new HashSet<string>(instruments.Count);

        foreach (var instrument in instruments)
        {
            if (!fundamentalsLookup.TryGetValue(instrument.Url, out var fundamental) ||
                !quotesLookup.TryGetValue(instrument.Symbol, out var quote))
                continue;

            var stockHistory = mapper.Map<StockHistory>(fundamental);
            mapper.Map(quote, stockHistory);
            //indicatorsLookup.TryGetValue(instrument.Symbol, out var indicator);

            stocksWithDetails.Add((instrument, stockHistory, null));//indicator
            processedSymbols.Add(instrument.Symbol);
        }

        blackList.UnionWith(symbols.Where(x => !processedSymbols.Contains(x)));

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
                var volumeChange = x.StockDetails.Volume - stockInfo.PrevVolume;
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
                var pricePercentIncreaseAtOpen = x.StockDetails.Open == 0
                    ? 0
                    : (1 - (x.StockDetails.PreviousClose / x.StockDetails.Open)) * 100;

                //Calculate VWAP
                stockInfo.PvQueue.Enqueue(x.StockDetails.BidPrice * volumeChange);
                var vwap = x.StockDetails.Volume == 0 ? 0 : stockInfo.PvQueue.Sum() / x.StockDetails.Volume;
                var vwapDiff = vwap == 0 ? 0 : (x.StockDetails.BidPrice - vwap) / vwap;

                //Calculate RSI
                var dayPriceChange = x.StockDetails.BidPrice - x.StockDetails.PreviousClose;
                var fourteenAvgGain = (x.Indicators.FourteenAvgGain * 13 + dayPriceChange) / 14;
                var fourteenAvgLoss = (x.Indicators.FourteenAvgLoss * 13 + dayPriceChange) / 14;
                var rsi = fourteenAvgLoss == 0
                    ? 0
                    : 100 - (100 / (1 + (fourteenAvgGain / fourteenAvgLoss)));

                //Calculate Eight EMA
                var multiplier = (2 / (8 + 1));
                var eightEma = x.StockDetails.BidPrice * multiplier + x.Indicators.EightEma * (1 - multiplier);

                var eightEmaDiff = eightEma == 0
                ? 0
                : (x.StockDetails.BidPrice - eightEma) / eightEma;

                if (stockInfo.BuyPrice > 0 &&
                    (stockInfo.BuyPrice > x.StockDetails.AskPrice * (float)1.02 &&
                     stockInfo.GracePeriod > _marketTraderConfiguration.GracePeriod ||
                     x.StockDetails.AskPrice > stockInfo.BuyPrice * (float)1.05))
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
                        stockInfo.BuyPrice = Math.Round(x.StockDetails.BidPrice * (float)1.05, 2,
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
                            $"{x.Stock.Symbol} | {stockInfo.BuyPrice} | {x.StockDetails.BidPrice} | {x.StockDetails.AskPrice} | {stockInfo.BuyDate}");
                    }

                    if (stockInfo.BuyPrice > 0)
                        stockInfo.GracePeriod++;
                }

                //Track previous
                stockInfo.PrevPrice = x.StockDetails.BidPrice;
                stockInfo.PrevVolume = x.StockDetails.Volume;
                //stockInfo.PrevPriceChangedOverAvg = priceChangedOverAvg;
                //stockInfo.PrevCumPriceChangedOverAvg = cumPriceChangedOverAvg;
                stockInfo.PrevCumVolumeChangedOverAvg = cumVolumeChangedOverAvg;
            }
            catch (Exception ex)
            {
                LogHelper.WriteToFile($"{x.Stock.Symbol} failed. {ex.Message}{Environment.NewLine}{ex.StackTrace}");
            }
        }

        try
        {
            var stockHistoriesToInsert = stocksWithDetails
                .Where(x => dictStockInfo.TryGetValue(x.Stock.Symbol, out var info) && info.IsUpdated)
                .Select(x => x.StockDetails)
                .ToList();

            if (stockHistoriesToInsert.Count > 0)
                await postgresService.BulkInsert(stockHistoriesToInsert, "stock_history", cancellationToken);
        }
        catch (Exception ex)
        {
            LogHelper.WriteToFile($"BulkInsert failed - {ex}");
        }
    }
}