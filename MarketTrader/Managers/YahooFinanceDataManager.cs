// using MarketTrader.WorkerService.Data;
// using MarketTrader.WorkerService.Helpers;
// using System;
// using System.Collections.Concurrent;
// using System.Collections.Generic;
// using System.Linq;
// using System.Threading.Tasks;
//
// namespace MarketTrader.WorkerService.Managers
// {
//     public class YahooFinanceDataManager
//     {
//         private YahooFinanceData yahooFinanceData;
//         public YahooFinanceDataManager(YahooFinanceData yahooFinanceData)
//         {
//             this.yahooFinanceData = yahooFinanceData;
//         }
//
//         public List<DataModels.YahooFinance.QuoteResult> GetAllStockDetails(List<string> stocks)
//         {
//             var stockDetails = new ConcurrentBag<DataModels.YahooFinance.QuoteResult>();
//             int detailCount = (int)Math.Ceiling(stocks.Count / 100.0);
//
//             Parallel.For(0,
//                 detailCount,
//                 new ParallelOptions() { MaxDegreeOfParallelism = 1 },
//                 x =>
//                 {
//                     List<string> stockPage = stocks.Skip(x * 100).Take(100).ToList();
//                     stockDetails.AddRange(RetryHelper.Execute(() => yahooFinanceData.GetQuotes(stockPage), 5000, 3));
//                 });
//
//             return stockDetails.ToList();
//         }
//
//         //public void HistoricalTest(string token, List<DataModels.Robinhood.Stock> stocks)
//         //{
//         //    List<string> symbols = stocks.Select(x => x.symbol).ToList();
//         //    symbols = new List<string>() { "DUO" };
//
//         //    List<DataModels.YahooFinance.QuoteResult> stockDetails = GetAllStockDetails(symbols);
//         //    var stocksWithDetails = stocks.Join(stockDetails,
//         //                           x => x.symbol,
//         //                           y => y.symbol,
//         //                           (x, y) =>
//         //                           {
//         //                               return new
//         //                               {
//         //                                   Stock = x,
//         //                                   StockDetails = y
//         //                               };
//         //                           }).GroupBy(x => x.Stock.symbol)
//         //                           .Select(x => x.MaxBy(y => y.Stock.updated_at).FirstOrDefault()).ToList();
//         //    double totalGains = 0;
//         //    var dictDailyStockInfo = stocksWithDetails.ToDictionary(x => x.Stock.symbol, y => new DailyStockInfo()
//         //    {
//         //        PriceChangedQueue = new FixedSizedQueue<double>(2)
//         //        //VolumeQueue = new FixedSizedQueue<double>(2)
//         //    });
//
//         //    foreach (var x in stocksWithDetails.Take(100).ToList())
//         //    {
//         //        try
//         //        {
//         //            List<DataModels.YahooFinance.Price> prices = oFactory.oYahooFinanceData.GetSameWeekHistory(x.Stock.symbol);
//
//         //            if (prices != null)
//         //            {
//         //                //DataModels.YahooFinance.Quote quote = result?.indicators?.quote?.SingleOrDefault();
//
//         //                //if (quote != null && result.timestamp != null)
//         //                //{
//         //                for (int i = 0; i < prices.Count - 1; i++)
//         //                {
//         //                    if (double.TryParse(prices[i].close, out double close) && double.TryParse(prices[i].open, out double open))
//         //                    {
//         //                        dictDailyStockInfo[x.Stock.symbol].Price = (close + open) / 2;
//         //                        DateTime dateTime = DateTimeOffset.FromUnixTimeSeconds(long.Parse(prices[i].date)).DateTime;
//         //                        double volume = double.TryParse(prices[i].volume, out double resultVolume) ? resultVolume : 0;
//         //                        //dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Enqueue(volume);
//
//         //                        if (dictDailyStockInfo[x.Stock.symbol].PrevPrice > 0)
//         //                        {
//         //                            dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Enqueue((dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].PrevPrice) - 1);
//
//         //                            if (dateTime.TimeOfDay > SettingsHelper.StartTime && dateTime.TimeOfDay < SettingsHelper.EndTime)
//         //                            {
//         //                                if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > (dictDailyStockInfo[x.Stock.symbol].Price * 1.02) && dictDailyStockInfo[x.Stock.symbol].GracePeriod > SettingsHelper.GracePeriod)
//         //                                {
//         //                                    dictDailyStockInfo[x.Stock.symbol].IsSold = true;
//         //                                    double gains = Math.Round((dictDailyStockInfo[x.Stock.symbol].BuyPrice / dictDailyStockInfo[x.Stock.symbol].Price - 1) * -100, 2, MidpointRounding.AwayFromZero);
//         //                                    totalGains += gains;
//         //                                    LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {dictDailyStockInfo[x.Stock.symbol].BuyPrice} | {gains}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate} | {dateTime.AddHours(-6)}");
//         //                                    break;
//         //                                }
//         //                                else
//         //                                {
//         //                                    double sum = dictDailyStockInfo[x.Stock.symbol].PriceChangedQueue.Sum();
//         //                                    //double volumeChangedThing = Math.Round(dictDailyStockInfo[x.Stock.symbol].VolumeQueue.Last() / dictDailyStockInfo[x.Stock.symbol].VolumeQueue.First() * 100, 2, MidpointRounding.AwayFromZero);
//         //                                    double volumeAvgChangedThing = Math.Round(volume / x.StockDetails.regularMarketVolume * 100, 2, MidpointRounding.AwayFromZero);
//         //                                    if (sum > SettingsHelper.PriceChangedThreshold && dictDailyStockInfo[x.Stock.symbol].BuyPrice == 0 && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].Price > dictDailyStockInfo[x.Stock.symbol].PeakPrice) // && volumeAvgChangedThing > 0
//         //                                    {
//         //                                        //dictDailyStockInfo[x.Stock.symbol].BuyVolumeChanged = volumeChangedThing;
//         //                                        dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum = volumeAvgChangedThing;
//         //                                        dictDailyStockInfo[x.Stock.symbol].BuyPrice = dictDailyStockInfo[x.Stock.symbol].Price;
//         //                                        dictDailyStockInfo[x.Stock.symbol].BuyDate = dateTime.AddHours(-6);
//         //                                    }
//         //                                }
//
//         //                                if (dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
//         //                                    dictDailyStockInfo[x.Stock.symbol].GracePeriod++;
//         //                            }
//         //                        }
//
//         //                        dictDailyStockInfo[x.Stock.symbol].PrevPrice = dictDailyStockInfo[x.Stock.symbol].Price;
//
//         //                        if (dictDailyStockInfo[x.Stock.symbol].PeakPrice < dictDailyStockInfo[x.Stock.symbol].Price)
//         //                            dictDailyStockInfo[x.Stock.symbol].PeakPrice = dictDailyStockInfo[x.Stock.symbol].Price;
//
//         //                        if (!dictDailyStockInfo[x.Stock.symbol].IsSold && dictDailyStockInfo[x.Stock.symbol].Price > 0 && dictDailyStockInfo[x.Stock.symbol].BuyPrice > 0)
//         //                        {
//         //                            double gains = Math.Round(dictDailyStockInfo[x.Stock.symbol].Price / dictDailyStockInfo[x.Stock.symbol].BuyPrice - 1, 2, MidpointRounding.AwayFromZero);
//         //                            totalGains += gains;
//         //                            LogHelper.WriteToFile($"{x.Stock.symbol} | {dictDailyStockInfo[x.Stock.symbol].BuyVolumeAvgSum} | {dictDailyStockInfo[x.Stock.symbol].BuyPrice} | {gains}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {dictDailyStockInfo[x.Stock.symbol].BuyDate}");
//         //                        }
//         //                    }
//         //                }
//         //            }
//         //        }
//         //        catch (Exception ex)
//         //        {
//         //            LogHelper.WriteToFile($"{x} failed: {ex.Message}");
//         //        }
//         //        Task.Delay(5000).Wait();
//         //    }
//         //}
//     }
// }
