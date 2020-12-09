using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Helpers.Sandhills.Telematics.API.Helpers;
using Microsoft.Extensions.Caching.Memory;
using MoreLinq;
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
        public RobinhoodDataManager(Factory factory, IMemoryCache cacheHelper)
        {
            this.oFactory = factory;
            this.cacheHelper = cacheHelper;
        }

        public List<Instrument> GetAllInstruments(string token)
        {
            string cacheKey = nameof(GetAllInstruments);

            return cacheHelper.GetOrCreate(cacheKey, x =>
            {
                x.SlidingExpiration = TimeSpan.FromSeconds(86400);

                return oFactory.oRobinhoodData.GetInstruments(token).Where(x => !string.IsNullOrWhiteSpace(x.symbol) && x.state == "active" && x.tradeable == true).ToList();
            });
        }

        public List<StockDetail> GetAllStockDetails(string token, List<string> symbols)
        {
            var stockDetails = new ConcurrentBag<StockDetail>();
            int detailPageCount = (int)Math.Ceiling(symbols.Count / 100.0);

            Parallel.For(0,
                detailPageCount,
                new ParallelOptions() { MaxDegreeOfParallelism = 5 },
                x =>
                {
                    List<string> stockPage = symbols.Skip(x * 100).Take(100).ToList();
                    stockDetails.AddRange(RetryHelper.Execute(() =>
                    oFactory.oRobinhoodData.GetStockDetails(token, stockPage).Where(x => double.TryParse(x.average_volume, out double avgVol) &&
                                                                                         avgVol > SettingsHelper.AverageVolumeMin &&
                                                                                         double.TryParse(x.market_cap, out double marketCap) &&
                                                                                         marketCap > SettingsHelper.MarketCapMin), 5000, 3));
                });

            return stockDetails.ToList();
        }

        public List<Quote> GetAllQuotes(string token, List<string> symbols)
        {
            var quotes = new ConcurrentBag<Quote>();
            int detailPageCount = (int)Math.Ceiling(symbols.Count / 100.0);

            Parallel.For(0,
                detailPageCount,
                new ParallelOptions() { MaxDegreeOfParallelism = 5 },
                x =>
                {
                    List<string> stockPage = symbols.Skip(x * 100).Take(100).ToList();
                    quotes.AddRange(RetryHelper.Execute(() =>
                    oFactory.oRobinhoodData.GetQuotes(token, stockPage).Where(x => !string.IsNullOrWhiteSpace(x?.symbol)).ToList(), 5000, 3));
                });

            return quotes.ToList();
        }

        public void HistoricalTest(string token, List<DataModels.Robinhood.Instrument> instruments)
        {
            //stocks = stocks.Where(x => x.symbol == "GMDA").ToList();
            List<string> symbols = instruments.Select(x => x.symbol).ToList();
            List<StockDetail> stockDetails = GetAllStockDetails(token, symbols);
            List<DataModels.Robinhood.Quote> quotes = oFactory.oRobinhoodDataManager.GetAllQuotes(token, symbols);

            var stocksWithDetails = instruments.Join(stockDetails,
                                   x => x.symbol,
                                   y => y.symbol,
                                   (x, y) =>
                                   {
                                       return new
                                       {
                                           Stock = x,
                                           StockDetails = y
                                       };
                                   })
                                   .GroupJoin(quotes,
                                   x => x.Stock.symbol,
                                   y => y.symbol,
                                   (x, y) =>
                                   {
                                       return new
                                       {
                                           Stock = x.Stock,
                                           StockDetails = x.StockDetails,
                                           Quote = y.FirstOrDefault()
                                       };
                                   });

            double totalGains = 0;
            var dictDailyStockInfo = stocksWithDetails.ToDictionary(x => x.Stock.symbol, y => new DailyStockInfo()
            {
                PriceChangedQueue = new FixedSizedQueue<double>(2),
                VolumeQueue = new FixedSizedQueue<double>(2)
            });

            //Hallelujah this can be multithreaded!!!
            Parallel.ForEach(stocksWithDetails, new ParallelOptions() { MaxDegreeOfParallelism = 10 }, x =>
            {
                List<Historical> historicals = oFactory.oRobinhoodData.GetHistoricalQuote(token, x.Stock.symbol);

                foreach (var y in historicals)
                {
                    //if (y.begins_at.TimeOfDay == SettingsHelper.StartTime && x.Quote != null && (1 - float.Parse(x.Quote.previous_close) / float.Parse(y.open_price)) > .2)
                    //   break;

                    dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Enqueue(y.volume);
                    dictDailyStockInfo[x.Stock.symbol].Price = (float.Parse(y.close_price) + float.Parse(y.open_price)) / 2;

                    if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
                        dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].PrevPrice) - 1);
                    if (y.begins_at.TimeOfDay >= SettingsHelper.StartTime && y.begins_at.TimeOfDay <= SettingsHelper.EndTime)
                    {
                        if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
                        {
                            if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0 && dictDailyStockInfo[x.Stock.symbol].BuyPrice > (dictDailyStockInfo[x.Stock.symbol].Price * 1.02) && dictDailyStockInfo[x.Stock.symbol].GracePeriod > 0)
                            {
                                dictDailyStockInfo[x.Stock.symbol].IsSold = true;
                                double gains = Math.Round((dictDailyStockInfo[x.Stock.symbol].BuyPrice / dictDailyStockInfo[x.Stock.symbol].Price - 1) * -1, 2, MidpointRounding.AwayFromZero);
                                totalGains += gains;
                                LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate} | {y.begins_at.AddHours(-6)}");
                                dictDailyStockInfo[x.Stock.symbol].BuyPrice = 0;
                            }
                            else
                            {
                                double sum = dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Sum();
                                double volumeChangedThing = Math.Round(dictDailyStockInfo[x.Stock.symbol].VolumeQueue.First() / dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Last() * 100, 2, MidpointRounding.AwayFromZero);
                                double volumeChangedAvgThing = Math.Round((y.volume / float.Parse(x.StockDetails.average_volume) * 100), 2, MidpointRounding.AwayFromZero);
                                if (sum > SettingsHelper.PriceChangedThreshold && dictDailyStockInfo[x.Stock.symbol].BuyPrice == 0 && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].Price > dictDailyStockInfo[x.Stock.symbol].PeakPrice && volumeChangedAvgThing > 5)
                                {
                                    dictDailyStockInfo[x.Stock.symbol].IsSold = false;
                                    dictDailyStockInfo[x.Stock.symbol].BuyVolumeChanged = volumeChangedThing;
                                    dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum = volumeChangedAvgThing;
                                    dictDailyStockInfo[x.Stock.symbol].BuyPrice = dictDailyStockInfo[x.Stock.symbol].Price;
                                    dictDailyStockInfo[x.Stock.symbol].BuyDate = y.begins_at.AddHours(-6);
                                }
                            }

                            if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
                                dictDailyStockInfo[x.Stock.symbol].GracePeriod++;
                        }
                    }
                    else
                    {
                        if (!dictDailyStockInfo[x.Stock.symbol].IsSold && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
                        {
                            double gains = Math.Round(dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].BuyPrice - 1, 2, MidpointRounding.AwayFromZero);
                            totalGains += gains;
                            LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate}");
                        }

                        //new day
                        if (y.begins_at.TimeOfDay >= SettingsHelper.EndTime)
                        {
                            dictDailyStockInfo[x.Stock.symbol] = new DailyStockInfo()
                            {
                                PriceChangedQueue = new FixedSizedQueue<double>(2),
                                VolumeQueue = new FixedSizedQueue<double>(2)
                            };
                        }
                    }

                    //Set prev and peak prices even while outside of buying time range
                    dictDailyStockInfo[x.Stock.symbol].PrevPrice = dictDailyStockInfo[x.Stock.symbol].Price;

                    if (dictDailyStockInfo[x.Stock.symbol].PeakPrice < dictDailyStockInfo[x.Stock.symbol].Price)
                        dictDailyStockInfo[x.Stock.symbol].PeakPrice = dictDailyStockInfo[x.Stock.symbol].Price;

                }
            });
        }

        public void StartTrading(string token, List<DataModels.Robinhood.Instrument> instruments, ref Dictionary<string, DailyStockInfo> dictStockInfo, ref HashSet<string> blackList)
        {
            List<string> symbols = instruments.Select(x => x.symbol).Except(blackList).ToList();
            List<StockDetail> stockDetails = GetAllStockDetails(token, symbols);
            List<DataModels.Robinhood.Quote> quotes = oFactory.oRobinhoodDataManager.GetAllQuotes(token, symbols);

            var stocksWithDetails = instruments.Join(stockDetails, x => x.url, y => y.instrument, (x, y) =>
                                    {
                                        return new
                                        {
                                            Stock = x,
                                            StockDetails = y
                                        };
                                    })
                                   .Join(quotes, x => x.Stock.symbol, y => y.symbol, (x, y) =>
                                    {
                                        return new
                                        {
                                            Stock = x.Stock,
                                            StockDetails = x.StockDetails,
                                            Quote = y
                                        };
                                    });

            foreach (var x in stocksWithDetails)
            {
                try
                {
                    if (!dictStockInfo.ContainsKey(x.Stock.symbol))
                    {
                        dictStockInfo.Add(x.Stock.symbol, new DailyStockInfo()
                        {
                            PriceChangedQueue = new FixedSizedQueue<double>(SettingsHelper.PriceChangedQueueLimit),
                            VolumeQueue = new FixedSizedQueue<double>(SettingsHelper.PriceChangedQueueLimit)
                        });
                    }

                    if (DateTime.UtcNow.TimeOfDay >= SettingsHelper.StartTime && DateTime.UtcNow.TimeOfDay <= SettingsHelper.EndTime && dictStockInfo[x.Stock.symbol].PrevPrice > 0)
                    {
                        //if (DateTime.UtcNow.TimeOfDay == SettingsHelper.StartTime && x.Quote != null && (1 - float.Parse(x.Quote.previous_close) / double.Parse(x.Quote.ask_price)) > .2)
                        //{
                        //    blackList.Add(x.Stock.symbol);
                        //    break;
                        //}

                        dictStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((double.Parse(x.Quote.ask_price) / dictStockInfo[x.Stock.symbol].PrevPrice) - 1);
                        float volume = float.TryParse(x.StockDetails.volume, out float result) ? result : 0;
                        dictStockInfo[x.Stock.symbol].VolumeQueue.Enqueue(volume);

                        if (dictStockInfo[x.Stock.symbol].BuyPrice > double.Parse(x.Quote.ask_price) * 1.02 && dictStockInfo[x.Stock.symbol].GracePeriod > SettingsHelper.GracePeriod && dictStockInfo[x.Stock.symbol].BuyPrice > 0)
                        {
                            //Sell
                            double sellPrice = Math.Round(double.Parse(x.Quote.ask_price) - .01, 2, MidpointRounding.AwayFromZero);
                            double gains = Math.Round((dictStockInfo[x.Stock.symbol].BuyPrice / double.Parse(x.Quote.ask_price) - 1) * -1, 2, MidpointRounding.AwayFromZero);
                            oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "sell", sellPrice.ToString(), x.StockDetails.instrument);
                            LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {gains}% | {dictStockInfo[x.Stock.symbol].BuyDate} | {DateTime.Now}");
                            dictStockInfo[x.Stock.symbol].BuyPrice = 0;
                        }
                        else
                        {
                            double sum = Math.Round(dictStockInfo[x.Stock.symbol].PriceChangedQueue.Sum() * 100, 2, MidpointRounding.AwayFromZero);
                            double volumeOverAvg = Math.Round((volume / float.Parse(x.StockDetails.average_volume) * 100), 2, MidpointRounding.AwayFromZero);
                            if (sum > SettingsHelper.PricePercentChangedMin && dictStockInfo[x.Stock.symbol].BuyPrice == 0 && double.Parse(x.Quote.ask_price) > 0 && double.Parse(x.Quote.ask_price) > dictStockInfo[x.Stock.symbol].PeakPrice && volumeOverAvg > SettingsHelper.volumeOverAvgMin)
                            {
                                //Buy
                                dictStockInfo[x.Stock.symbol].BuyVolumeAvgSum = volumeOverAvg;
                                dictStockInfo[x.Stock.symbol].BuyPrice = Math.Round(double.Parse(x.Quote.bid_price) + .01, 2, MidpointRounding.AwayFromZero);
                                dictStockInfo[x.Stock.symbol].BuyDate = DateTime.Now;
                                oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "buy", dictStockInfo[x.Stock.symbol].BuyPrice.ToString(), x.StockDetails.instrument);
                                LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {dictStockInfo[x.Stock.symbol].BuyDate}");
                            }

                            if (dictStockInfo[x.Stock.symbol].BuyPrice > 0)
                                dictStockInfo[x.Stock.symbol].GracePeriod++;
                        }
                    }

                    //Track previous price
                    dictStockInfo[x.Stock.symbol].PrevPrice = double.Parse(x.Quote.ask_price);

                    //Track peak price
                    if (dictStockInfo[x.Stock.symbol].PeakPrice < double.Parse(x.Quote.ask_price))
                        dictStockInfo[x.Stock.symbol].PeakPrice = double.Parse(x.Quote.ask_price);
                }
                catch (Exception ex)
                {
                    LogHelper.WriteToFile($"{x} failed. {ex.Message}");
                }
            }
        }
    }
}