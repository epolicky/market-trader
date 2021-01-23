using AutoMapper;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Helpers.Sandhills.Telematics.API.Helpers;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers
{
    public class RobinhoodDataManager
    {
        private Factory oFactory;
        private readonly IMemoryCache cacheHelper;
        private readonly IMapper mapper;
        public RobinhoodDataManager(Factory factory, IMemoryCache cacheHelper, IMapper mapper)
        {
            this.oFactory = factory;
            this.cacheHelper = cacheHelper;
            this.mapper = mapper;
        }

        public List<Instrument> GetAllInstruments(string token)
        {
            string cacheKey = nameof(GetAllInstruments);

            return cacheHelper.GetOrCreate(cacheKey, x =>
            {
                x.SlidingExpiration = TimeSpan.FromSeconds(86400);

                return oFactory.oRobinhoodData.GetInstruments(token).Where(x => !string.IsNullOrWhiteSpace(x.symbol) && x.state == "active" && x.tradeable == true && x.type != "etp").ToList();
            });
        }

        public List<StockDetail> GetAllFundamentals(string token, List<string> symbols)
        {
            var stockDetails = new ConcurrentBag<StockDetail>();
            int detailPageCount = (int)Math.Ceiling(symbols.Count / 100.0);

            Parallel.For(0,
                detailPageCount,
                new ParallelOptions() { MaxDegreeOfParallelism = 10 },
                x =>
                {
                    List<string> stockPage = symbols.Skip(x * 100).Take(100).ToList();
                    stockDetails.AddRange(RetryHelper.Execute(() =>
                    oFactory.oRobinhoodData.GetStockDetails(token, stockPage).Where(x => x.average_volume.HasValue &&
                                                                                         x.market_cap > SettingsHelper.MarketCapMin &&
                                                                                         x.average_volume > SettingsHelper.AverageVolumeMin), 5000, 3));
                });

            return stockDetails.ToList();
        }

        public List<Quote> GetAllQuotes(string token, List<string> symbols)
        {
            var quotes = new ConcurrentBag<Quote>();
            int detailPageCount = (int)Math.Ceiling(symbols.Count / 100.0);

            Parallel.For(0,
                detailPageCount,
                new ParallelOptions() { MaxDegreeOfParallelism = 10 },
                x =>
                {
                    List<string> stockPage = symbols.Skip(x * 100).Take(100).ToList();
                    quotes.AddRange(RetryHelper.Execute(() =>
                    oFactory.oRobinhoodData.GetQuotes(token, stockPage).Where(x => !string.IsNullOrWhiteSpace(x?.symbol)).ToList(), 5000, 3));
                });

            return quotes.ToList();
        }


        public void StartTrading(string token, List<DataModels.Robinhood.Instrument> instruments, ref Dictionary<string, DailyStockInfo> dictStockInfo, ref HashSet<string> blackList)
        {
            //Get related fundamentals and quotes
            List<string> symbols = instruments.Select(x => x.symbol).Except(blackList).ToList();
            Task<List<StockDetail>> fundamentalsTask = Task.Run(() => GetAllFundamentals(token, symbols));
            Task<List<Quote>> quotesTask = Task.Run(() => GetAllQuotes(token, symbols));
            Task.WhenAll(fundamentalsTask, quotesTask).Wait();

            //Join and parse details into one object to store in postgresql.
            var stocksWithDetails = instruments.Join(fundamentalsTask.Result, x => x.url, y => y.instrument, (x, y) =>
            {
                return new { Stock = x, StockDetails = mapper.Map<StockHistory>(y) };
            })
            .Join(quotesTask.Result, x => x.Stock.symbol, y => y.symbol, (x, y) =>
            {
                return new { x.Stock, StockDetails = mapper.Map(y, x.StockDetails) };
            });

            blackList.AddRange(symbols.Except(stocksWithDetails.Select(x => x.Stock.symbol)));

            foreach (var x in stocksWithDetails)
            {
                try
                {
                    if (!dictStockInfo.ContainsKey(x.Stock.symbol))
                    {
                        dictStockInfo.Add(x.Stock.symbol, new DailyStockInfo()
                        {
                            PriceChangedPercentQueue = new FixedSizedQueue<double>(SettingsHelper.QueueLimit),
                            PriceChangedQueue = new FixedSizedQueue<double>(SettingsHelper.QueueLimit),
                            VolumeChangedPercentages = new List<double>()
                        });
                    }

                    if (dictStockInfo[x.Stock.symbol].PrevPrice > 0)
                    {
                        if (x.StockDetails.updated_at > dictStockInfo[x.Stock.symbol].LastUpdatedTime)
                        {
                            dictStockInfo[x.Stock.symbol].LastUpdatedTime = x.StockDetails.updated_at;
                            dictStockInfo[x.Stock.symbol].IsUpdated = true;
                        }
                        else
                        {
                            dictStockInfo[x.Stock.symbol].IsUpdated = false;
                            continue;
                        }

                        double priceChanged = x.StockDetails.bid_price - dictStockInfo[x.Stock.symbol].PrevPrice;
                        dictStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue(priceChanged);
                        dictStockInfo[x.Stock.symbol].PriceChangedPercentQueue.Enqueue(priceChanged / dictStockInfo[x.Stock.symbol].PrevPrice);
                        double volumeChangedPercent = (x.StockDetails.volume - dictStockInfo[x.Stock.symbol].PrevVolume) / (x.StockDetails.average_volume.Value / 2880);
                        dictStockInfo[x.Stock.symbol].VolumeChangedPercentages.Add(volumeChangedPercent - dictStockInfo[x.Stock.symbol].PrevVolumeChangedPercent);

                        if (dictStockInfo[x.Stock.symbol].BuyPrice > 0 &&
                            ((dictStockInfo[x.Stock.symbol].BuyPrice > x.StockDetails.ask_price * 1.02 && dictStockInfo[x.Stock.symbol].GracePeriod > SettingsHelper.GracePeriod) ||
                            (x.StockDetails.ask_price > dictStockInfo[x.Stock.symbol].BuyPrice * 1.05)))
                        {
                            //Sell
                            double sellPrice = Math.Round(x.StockDetails.ask_price - (x.StockDetails.ask_price * .0025), 2, MidpointRounding.AwayFromZero);
                            double gains = Math.Round((dictStockInfo[x.Stock.symbol].BuyPrice / x.StockDetails.ask_price - 1) * -1, 2, MidpointRounding.AwayFromZero);
                            //oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "sell", sellPrice.ToString(), x.StockDetails.instrument, dictStockInfo[x.Stock.symbol].BuyQuantity);
                            LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {gains}% | {dictStockInfo[x.Stock.symbol].BuyDate} | {DateTime.Now}");
                            dictStockInfo[x.Stock.symbol].BuyPrice = 0;
                            dictStockInfo[x.Stock.symbol].GracePeriod = 0;
                            dictStockInfo[x.Stock.symbol].BuyQuantity = 0;
                        }
                        else
                        {
                            if (dictStockInfo[x.Stock.symbol].LastUpdatedTime.TimeOfDay <= SettingsHelper.BuyEndTime &&
                                dictStockInfo[x.Stock.symbol].BuyPrice == 0 &&
                                dictStockInfo[x.Stock.symbol].PriceChangedPercentQueue.First() > SettingsHelper.PriceChangedPercentMin &&
                                dictStockInfo[x.Stock.symbol].PriceChangedPercentQueue.Sum() > dictStockInfo[x.Stock.symbol].PriceChangedQueue.StandardDeviation() + SettingsHelper.CumPriceChangedPercentMin &&
                                volumeChangedPercent > SettingsHelper.VolumeChangedPercentMin &&
                                volumeChangedPercent / dictStockInfo[x.Stock.symbol].VolumeChangedPercentages.TakeLast(SettingsHelper.QueueLimit).StandardDeviation() > 2 &&
                                dictStockInfo[x.Stock.symbol].VolumeChangedPercentages.TakeLast(SettingsHelper.QueueLimit).StandardDeviation() > dictStockInfo[x.Stock.symbol].VolumeChangedPercentages.StandardDeviation())
                            {
                                //Buy
                                dictStockInfo[x.Stock.symbol].BuyPrice = Math.Round(x.StockDetails.bid_price * 1.05, 2, MidpointRounding.AwayFromZero);
                                dictStockInfo[x.Stock.symbol].BuyDate = DateTime.Now;
                                dictStockInfo[x.Stock.symbol].BuyQuantity = (int)Math.Floor(SettingsHelper.MaxBet / dictStockInfo[x.Stock.symbol].BuyPrice);

                                //Order order = oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "buy", dictStockInfo[x.Stock.symbol].BuyPrice.ToString(), x.StockDetails.instrument, dictStockInfo[x.Stock.symbol].BuyQuantity);

                                //int attempts = 0;
                                //while (!order.average_price.HasValue && attempts < 10)
                                //{
                                //    Task.Delay(1000).Wait();

                                //    order = oFactory.oRobinhoodData.GetOrder(token, order.id);
                                //    attempts++;
                                //}

                                //dictStockInfo[x.Stock.symbol].BuyPrice = order.average_price.Value;
                                LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {dictStockInfo[x.Stock.symbol].BuyDate}");
                            }

                            if (dictStockInfo[x.Stock.symbol].BuyPrice > 0)
                                dictStockInfo[x.Stock.symbol].GracePeriod++;
                        }

                        dictStockInfo[x.Stock.symbol].PrevVolumeChangedPercent = volumeChangedPercent;
                    }

                    //Track previous price
                    dictStockInfo[x.Stock.symbol].PrevPrice = x.StockDetails.bid_price;
                    dictStockInfo[x.Stock.symbol].PrevVolume = x.StockDetails.volume;
                }
                catch (Exception ex)
                {
                    LogHelper.WriteToFile($"{x} failed. {ex.Message}");
                }
            }
            Dictionary<string, DailyStockInfo> TempDictStockInfo = dictStockInfo;
            PostgreSQLHelper.BulkInsert(stocksWithDetails.Where(x => TempDictStockInfo[x.Stock.symbol].IsUpdated).Select(x => x.StockDetails).ToList(), "stockhistory");
        }

        //public void HistoricalTest(string token, List<DataModels.Robinhood.Instrument> instruments)
        //{
        //    //stocks = stocks.Where(x => x.symbol == "GMDA").ToList();
        //    List<string> symbols = instruments.Select(x => x.symbol).ToList();
        //    List<StockDetail> stockDetails = GetAllFundamentals(token, symbols);
        //    List<DataModels.Robinhood.Quote> quotes = GetAllQuotes(token, symbols);

        //    var stocksWithDetails = instruments.Join(stockDetails,
        //                           x => x.symbol,
        //                           y => y.symbol,
        //                           (x, y) =>
        //                           {
        //                               return new
        //                               {
        //                                   Stock = x,
        //                                   StockDetails = y
        //                               };
        //                           })
        //                           .GroupJoin(quotes,
        //                           x => x.Stock.symbol,
        //                           y => y.symbol,
        //                           (x, y) =>
        //                           {
        //                               return new
        //                               {
        //                                   Stock = x.Stock,
        //                                   StockDetails = x.StockDetails,
        //                                   Quote = y.FirstOrDefault()
        //                               };
        //                           });

        //    double totalGains = 0;
        //    var dictDailyStockInfo = stocksWithDetails.ToDictionary(x => x.Stock.symbol, y => new DailyStockInfo()
        //    {
        //        PriceChangedQueue = new FixedSizedQueue<double>(2),
        //        //VolumeQueue = new FixedSizedQueue<double>(2)
        //    });

        //    //Hallelujah this can be multithreaded!!!
        //    Parallel.ForEach(stocksWithDetails, new ParallelOptions() { MaxDegreeOfParallelism = 10 }, x =>
        //    {
        //        List<Historical> historicals = oFactory.oRobinhoodData.GetHistoricalQuote(token, x.Stock.symbol);

        //        foreach (var y in historicals)
        //        {
        //            //if (y.begins_at.TimeOfDay == SettingsHelper.StartTime && x.Quote != null && (1 - float.Parse(x.Quote.previous_close) / float.Parse(y.open_price)) > .2)
        //            //   break;

        //            //dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Enqueue(y.volume);
        //            dictDailyStockInfo[x.Stock.symbol].Price = (float.Parse(y.close_price) + float.Parse(y.open_price)) / 2;

        //            if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
        //                dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].PrevPrice) - 1);
        //            if (y.begins_at.TimeOfDay >= SettingsHelper.StartTime && y.begins_at.TimeOfDay <= SettingsHelper.EndTime)
        //            {
        //                if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
        //                {
        //                    if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0 && dictDailyStockInfo[x.Stock.symbol].BuyPrice > (dictDailyStockInfo[x.Stock.symbol].Price * 1.02) && dictDailyStockInfo[x.Stock.symbol].GracePeriod > 0)
        //                    {
        //                        dictDailyStockInfo[x.Stock.symbol].IsSold = true;
        //                        double gains = Math.Round((dictDailyStockInfo[x.Stock.symbol].BuyPrice / dictDailyStockInfo[x.Stock.symbol].Price - 1) * -1, 2, MidpointRounding.AwayFromZero);
        //                        totalGains += gains;
        //                        LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate} | {y.begins_at.AddHours(-6)}");
        //                        dictDailyStockInfo[x.Stock.symbol].BuyPrice = 0;
        //                    }
        //                    else
        //                    {
        //                        double sum = dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Sum();
        //                        //double volumeChangedThing = Math.Round(dictDailyStockInfo[x.Stock.symbol].VolumeQueue.First() / dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Last() * 100, 2, MidpointRounding.AwayFromZero);
        //                        double volumeChangedAvgThing = Math.Round(y.volume / x.StockDetails.average_volume.Value * 100, 2, MidpointRounding.AwayFromZero);
        //                        if (sum > SettingsHelper.PriceChangedThreshold && dictDailyStockInfo[x.Stock.symbol].BuyPrice == 0 && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].Price > dictDailyStockInfo[x.Stock.symbol].PeakPrice && volumeChangedAvgThing > 5)
        //                        {
        //                            dictDailyStockInfo[x.Stock.symbol].IsSold = false;
        //                            //dictDailyStockInfo[x.Stock.symbol].BuyVolumeChanged = volumeChangedThing;
        //                            dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum = volumeChangedAvgThing;
        //                            dictDailyStockInfo[x.Stock.symbol].BuyPrice = dictDailyStockInfo[x.Stock.symbol].Price;
        //                            dictDailyStockInfo[x.Stock.symbol].BuyDate = y.begins_at.AddHours(-6);
        //                        }
        //                    }

        //                    if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
        //                        dictDailyStockInfo[x.Stock.symbol].GracePeriod++;
        //                }
        //            }
        //            else
        //            {
        //                if (!dictDailyStockInfo[x.Stock.symbol].IsSold && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
        //                {
        //                    double gains = Math.Round(dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].BuyPrice - 1, 2, MidpointRounding.AwayFromZero);
        //                    totalGains += gains;
        //                    LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate}");
        //                }

        //                //new day
        //                if (y.begins_at.TimeOfDay >= SettingsHelper.EndTime)
        //                {
        //                    dictDailyStockInfo[x.Stock.symbol] = new DailyStockInfo()
        //                    {
        //                        PriceChangedQueue = new FixedSizedQueue<double>(2)
        //                        //VolumeQueue = new FixedSizedQueue<double>(2)
        //                    };
        //                }
        //            }

        //            //Set prev and peak prices even while outside of buying time range
        //            dictDailyStockInfo[x.Stock.symbol].PrevPrice = dictDailyStockInfo[x.Stock.symbol].Price;

        //            if (dictDailyStockInfo[x.Stock.symbol].PeakPrice < dictDailyStockInfo[x.Stock.symbol].Price)
        //                dictDailyStockInfo[x.Stock.symbol].PeakPrice = dictDailyStockInfo[x.Stock.symbol].Price;

        //        }
        //    });
        //}

        //public List<DataModels.Robinhood.Stock> GetStocksByAllLists(string token)
        //{
        //    var stocks = new ConcurrentBag<Stock>();

        //    //Get stock lists
        //    //TODO: cache this...
        //    List<string> lists = oFactory.oRobinhoodData.GetListIDs(token);

        //    //Get distinct filtered down stocks by lists.
        //    Parallel.ForEach(lists,
        //        new ParallelOptions() { MaxDegreeOfParallelism = 5 },
        //        x =>
        //        {
        //            List<DataModels.Robinhood.Stock> stockList = RetryHelper.Execute(() => oFactory.oRobinhoodData.GetStocks(token, x)
        //                            .Where(y => y.us_tradability == "tradable" &&
        //                               y.open_positions > SettingsHelper.OpenPositionsMin &&
        //                               !string.IsNullOrWhiteSpace(y.symbol) &&
        //                               !y.symbol.Contains(".")).ToList(), 5000, 3);
        //            stocks.AddRange(stockList);
        //        });

        //    return stocks?.ToList();
        //}
    }
}