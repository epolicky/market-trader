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
                    stockDetails.AddRange(RetryHelper.Execute(() => oFactory.oRobinhoodData.GetStockDetails(token, stockPage).Where(x => float.Parse(x.average_volume) > SettingsHelper.AverageVolumeMin), 5000, 3));
                });

            return stockDetails.ToList();
        }

        public void HistoricalTest(string token, List<DataModels.Robinhood.Stock> stocks)
        {
            //stocks = stocks.Where(x => x.symbol == "VERI").ToList();
            List<string> symbols = stocks.Select(x => x.symbol).ToList();
            List<StockDetail> stockDetails = GetAllStockDetails(token, symbols);

            var stocksWithDetails = stocks.Join(stockDetails,
                                   x => x.symbol,
                                   y => y.symbol,
                                   (x, y) =>
                                   {
                                       return new
                                       {
                                           Stock = x,
                                           StockDetails = y
                                       };
                                   }).GroupBy(x => x.Stock.symbol)
                                   .Select(x => x.MaxBy(y => y.Stock.updated_at).FirstOrDefault()).ToList();

            double totalGains = 0;
            var dictDailyStockInfo = stocksWithDetails.ToDictionary(x => x.Stock.symbol, y => new DailyStockInfo()
            {
                PriceChangedQueue = new FixedSizedQueue<float>(2),
                VolumeChangedQueue = new FixedSizedQueue<float>(2)
            });

            //Hallelujah this can be multithreaded!!!
            Parallel.ForEach(stocksWithDetails, new ParallelOptions() { MaxDegreeOfParallelism = 10 }, x =>
            {
                List<Historical> historicals = oFactory.oRobinhoodData.GetHistoricalQuote(token, x.Stock.symbol);

                foreach (var y in historicals)
                {
                    dictDailyStockInfo[x.Stock.symbol].VolumeChangedQueue.Enqueue(y.volume);
                    dictDailyStockInfo[x.Stock.symbol].Price = (float.Parse(y.close_price) + float.Parse(y.open_price)) / 2;

                    if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
                        dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].PrevPrice) - 1);
                    if (y.begins_at.TimeOfDay >= SettingsHelper.StartTime && y.begins_at.TimeOfDay <= SettingsHelper.EndTime)
                    {
                        if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
                        {
                            if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > (dictDailyStockInfo[x.Stock.symbol].Price * 1.02) && dictDailyStockInfo[x.Stock.symbol].GracePeriod > SettingsHelper.GracePeriod)
                            {
                                dictDailyStockInfo[x.Stock.symbol].IsSold = true;
                                double gains = Math.Round((dictDailyStockInfo[x.Stock.symbol].BuyPrice / dictDailyStockInfo[x.Stock.symbol].Price - 1) * -1, 2, MidpointRounding.AwayFromZero);
                                totalGains += gains;
                                LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeChanged} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate} | {y.begins_at.AddHours(-6)}");
                                break;
                            }
                            else
                            {
                                float sum = dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Sum();
                                double volumeChangedThing = Math.Round(dictDailyStockInfo[x.Stock.symbol].VolumeChangedQueue.First() / dictDailyStockInfo[x.Stock.symbol].VolumeChangedQueue.Last() * 100, 2, MidpointRounding.AwayFromZero);
                                double volumeChangedAvgThing = Math.Round((y.volume / float.Parse(x.StockDetails.average_volume) * 100), 2, MidpointRounding.AwayFromZero);
                                if (sum > SettingsHelper.PriceChangedThreshold && dictDailyStockInfo[x.Stock.symbol].BuyPrice == 0 && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].Price > dictDailyStockInfo[x.Stock.symbol].PeakPrice && volumeChangedAvgThing > SettingsHelper.volumeOverAvgMin)
                                {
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
                            LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeChanged} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate}");
                        }

                        //new day
                        if (y.begins_at.TimeOfDay >= SettingsHelper.EndTime)
                        {
                            dictDailyStockInfo[x.Stock.symbol] = new DailyStockInfo()
                            {
                                PriceChangedQueue = new FixedSizedQueue<float>(2),
                                VolumeChangedQueue = new FixedSizedQueue<float>(2)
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

        public void StartTrading(string token, List<DataModels.Robinhood.Stock> stocks)
        {
            List<string> symbols = stocks.Select(x => x.symbol).ToList();
            List<StockDetail> stockDetails = GetAllStockDetails(token, symbols);

            var stocksWithDetails = stocks.Join(stockDetails,
                                   x => x.symbol,
                                   y => y.symbol,
                                   (x, y) =>
                                   {
                                       return new
                                       {
                                           Stock = x,
                                           StockDetails = y
                                       };
                                   });

            var dictStockInfo = new Dictionary<string, DailyStockInfo>();
            Parallel.ForEach(stocksWithDetails, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, x =>
             {
                 try
                 {
                     if (!dictStockInfo.ContainsKey(x.Stock.symbol))
                         dictStockInfo.Add(x.Stock.symbol, new DailyStockInfo());

                     if (DateTime.Now.TimeOfDay >= SettingsHelper.StartTime && DateTime.Now.TimeOfDay <= SettingsHelper.EndTime && dictStockInfo[x.Stock.symbol].PrevPrice > 0)
                     {
                         dictStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((x.Stock.price / dictStockInfo[x.Stock.symbol].PrevPrice) - 1);
                         float volume = float.TryParse(x.StockDetails.volume, out float result) ? result : 0;
                         dictStockInfo[x.Stock.symbol].VolumeChangedQueue.Enqueue(volume);

                         if (dictStockInfo[x.Stock.symbol].BuyPrice > x.Stock.price && dictStockInfo[x.Stock.symbol].GracePeriod > SettingsHelper.GracePeriod)
                         {
                             //Sell
                             double gains = Math.Round((dictStockInfo[x.Stock.symbol].BuyPrice / x.Stock.price - 1) * -1, 2, MidpointRounding.AwayFromZero);
                             oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "sell", x.Stock.price.ToString(), x.StockDetails.instrument);
                             LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyVolumeChanged} | {dictStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {gains}% | {dictStockInfo[x.Stock.symbol].BuyDate} | {DateTime.Now}");
                             dictStockInfo[x.Stock.symbol].BuyPrice = 0;
                         }
                         else
                         {
                             double sum = Math.Round(dictStockInfo[x.Stock.symbol].PriceChangedQueue.Sum() * 100, 2, MidpointRounding.AwayFromZero);
                             double volumeChanged = Math.Round(dictStockInfo[x.Stock.symbol].VolumeChangedQueue.Last() / dictStockInfo[x.Stock.symbol].VolumeChangedQueue.First() * 100, 2, MidpointRounding.AwayFromZero);
                             double volumeOverAvg = Math.Round((volume / float.Parse(x.StockDetails.average_volume) * 100), 2, MidpointRounding.AwayFromZero);
                             if (sum > SettingsHelper.PricePercentChangedMin && dictStockInfo[x.Stock.symbol].BuyPrice == 0 && x.Stock.price > 0 && x.Stock.price > dictStockInfo[x.Stock.symbol].PeakPrice && volumeOverAvg > SettingsHelper.volumeOverAvgMin)
                             {
                                 //Buy
                                 dictStockInfo[x.Stock.symbol].BuyVolumeChanged = volumeChanged;
                                 dictStockInfo[x.Stock.symbol].BuyVolumeAvgSum = volumeOverAvg;
                                 dictStockInfo[x.Stock.symbol].BuyPrice = x.Stock.price;
                                 dictStockInfo[x.Stock.symbol].BuyDate = DateTime.Now;
                                 oFactory.oRobinhoodData.Order(token, x.Stock.symbol, "buy", x.Stock.price.ToString(), x.StockDetails.instrument);
                                 LogHelper.WriteToFile($"{x.Stock.symbol} | {dictStockInfo[x.Stock.symbol].BuyVolumeChanged} | {dictStockInfo[x.Stock.symbol].BuyPrice} | {dictStockInfo[x.Stock.symbol].BuyDate}");
                             }

                             if (dictStockInfo[x.Stock.symbol].BuyPrice > 0)
                                 dictStockInfo[x.Stock.symbol].GracePeriod++;
                         }
                     }

                     //Track previous price
                     dictStockInfo[x.Stock.symbol].PrevPrice = x.Stock.price;

                     //Track peak price
                     if (dictStockInfo[x.Stock.symbol].PeakPrice < x.Stock.price)
                         dictStockInfo[x.Stock.symbol].PeakPrice = x.Stock.price;
                 }
                 catch (Exception ex)
                 {
                     LogHelper.WriteToFile($"{x} failed. {ex.Message}");
                 }
             });
        }
    }
}