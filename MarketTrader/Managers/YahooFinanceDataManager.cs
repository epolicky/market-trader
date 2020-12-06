using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Helpers.Sandhills.Telematics.API.Helpers;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers
{
    public class YahooFinanceDataManager
    {
        private Factory oFactory;
        public YahooFinanceDataManager(Factory factory)
        {
            oFactory = factory;
        }

        public void HistoricalTest(string token, List<string> stocks)
        {
            stocks = new List<string>() { "WORK" };
            var stockDetails = new ConcurrentBag<StockDetail>();
            int detailCount = (int)Math.Ceiling(stocks.Count / 100.0);

            Parallel.For(0,
                detailCount,
                new ParallelOptions() { MaxDegreeOfParallelism = 5 },
                x =>
                {
                    List<string> stockPage = stocks.Skip(x * 100).Take(100).ToList();
                    stockDetails.AddRange(RetryHelper.Execute(() => oFactory.oRobinhoodData.GetStockDetails(token, stockPage), 5000, 3));
                });

            var stocksWithDetails = stocks.Join(stockDetails,
                                   x => x,
                                   y => y.symbol,
                                   (x, y) =>
                                   {
                                       return new
                                       {
                                           Stock = x,
                                           StockDetails = y
                                       };
                                   });
            double totalGains = 0;
            foreach (var x in stocksWithDetails)
            {
                try
                {
                    DataModels.YahooFinance.Result result = oFactory.oYahooFinanceData.GetV8QueryData(x.Stock);

                    if (result != null)
                    {
                        bool issold = false;
                        float peakPrice = 0;
                        float buyPrice = 0;
                        int gracePeriod = 0;
                        DateTime buyDate = DateTime.Now;
                        var queue = new FixedSizedQueue<float>(SettingsHelper.PriceChangedQueueLimit);
                        var volumeQueue = new FixedSizedQueue<float>(SettingsHelper.PriceChangedQueueLimit);
                        var volumeChangedQueue = new FixedSizedQueue<double>(SettingsHelper.PriceChangedQueueLimit);
                        string buyVolumeString = "";

                        DataModels.YahooFinance.Quote quote = result?.indicators?.quote?.SingleOrDefault();

                        if (quote != null && result.timestamp != null)
                        {
                            float prevPrice = 0;
                            float prevVolume = 0;
                            float price = 0;
                            float volume = 0;
                            double buyVolumeSum = 0;
                            double buyVolumeAvgSum = 0;
                            for (int i = 0; i < result.timestamp.Length; i++)
                            {
                                DateTime dateTime = DateTimeOffset.FromUnixTimeSeconds(result.timestamp[i]).DateTime;

                                if (quote.open[i].HasValue && quote.close[i].HasValue)
                                {
                                    price = (quote.close[i].Value + quote.open[i].Value) / 2;
                                    volume = quote.volume[i].Value;
                                    if (dateTime.TimeOfDay > SettingsHelper.StartTime && dateTime.TimeOfDay < SettingsHelper.EndTime)
                                    {

                                        if (prevPrice > 0)
                                        {
                                            volumeQueue.Enqueue(volume);
                                            queue.Enqueue((price / prevPrice) - 1);
                                            if (buyPrice > (price * 1.01) && gracePeriod > SettingsHelper.GracePeriod)
                                            {
                                                issold = true;
                                                double gains = Math.Round((buyPrice / price - 1) * -1, 2, MidpointRounding.AwayFromZero);
                                                totalGains += gains;
                                                LogHelper.WriteToFile($"{result.meta?.symbol} | {buyVolumeSum} | {buyVolumeAvgSum} | {x.StockDetails.high_52_weeks} | {buyPrice} | {price} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {buyDate} | {dateTime.AddHours(-6)}");
                                                break;
                                            }
                                            else
                                            {
                                                float sum = queue.Sum();
                                                double volumeChangedThing = Math.Round(volumeQueue.Last() / volumeQueue.First() * 100, 2, MidpointRounding.AwayFromZero);
                                                double volumeAvgChangedThing = Math.Round(volume / float.Parse(x.StockDetails.average_volume) * 100, 2, MidpointRounding.AwayFromZero);
                                                if (sum > SettingsHelper.PriceChangedThreshold && buyPrice == 0 && price > 0 && price > peakPrice && volumeAvgChangedThing > 10)
                                                {
                                                    buyVolumeSum = volumeChangedThing;
                                                    buyVolumeAvgSum = volumeAvgChangedThing;
                                                    buyVolumeString = string.Join(",", volumeQueue);
                                                    buyPrice = price;
                                                    buyDate = dateTime.AddHours(-6);
                                                }
                                            }

                                            if (buyPrice > 0)
                                                gracePeriod++;
                                        }


                                    }
                                    prevPrice = price;
                                    prevVolume = volume;

                                    if (peakPrice < price)
                                        peakPrice = price;
                                }
                            }

                            if (!issold && price > 0 && buyPrice > 0)
                            {
                                double gains = Math.Round(price / buyPrice - 1, 2, MidpointRounding.AwayFromZero);
                                totalGains += gains;
                                LogHelper.WriteToFile($"{result.meta?.symbol} | {buyVolumeSum} | {buyVolumeAvgSum}| {x.StockDetails.high_52_weeks} | {price} | {buyPrice} | {Math.Round(gains * 100, 2, MidpointRounding.AwayFromZero)}% | {Math.Round(totalGains * 100, 2, MidpointRounding.AwayFromZero)}% | {buyDate}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.WriteToFile($"{x} failed: {ex.Message}");
                }
            }
        }
    }
}
