using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Helpers.Sandhills.Telematics.API.Helpers;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers
{
    public class WorkerManager
    {
        private readonly IMemoryCache cacheHelper;
        private Factory oFactory;
        public WorkerManager(Factory factory, IMemoryCache cacheHelper)
        {
            this.oFactory = factory;
            this.cacheHelper = cacheHelper;
        }

        public async Task Run(CancellationToken stoppingToken)
        {
            var dictStockInfo = new Dictionary<string, DailyStockInfo>();
            var blackList = new HashSet<string>();

            //Get an auth token
            Token token = RetryHelper.Execute(() => oFactory.oRobinhoodData.GetToken(), 5000, 3);

            if (!string.IsNullOrWhiteSpace(token?.access_token))
            {
                List<DataModels.Robinhood.Instrument> instruments = oFactory.oRobinhoodDataManager.GetAllInstruments(token.access_token);

                if (instruments.Any())
                {
                    while (!stoppingToken.IsCancellationRequested)
                    {

                        LogHelper.WriteToFile(DateTime.Now.ToString("HH:mm:ss"), true);

                        //if (DateTime.Now.TimeOfDay > new TimeSpan(8, 30, 0) && DateTime.Now.TimeOfDay < new TimeSpan(15, 0, 0))
                        //{
                        //oFactory.oRobinhoodDataManager.StartTrading(token.access_token, instruments, ref dictStockInfo, ref blackList);
                        //oFactory.oYahooFinanceDataManager.HistoricalTest(token.access_token, stocks);
                        oFactory.oRobinhoodDataManager.HistoricalTest(token.access_token, instruments);
                        //}

                        await Task.Delay(40000, stoppingToken);
                    }
                }
                else
                    LogHelper.WriteToFile($"Didn't return any instruments.");

            }
        }

        public List<DataModels.Robinhood.Stock> GetStocksByAllLists(string token)
        {
            var stocks = new ConcurrentBag<Stock>();

            //Get stock lists
            //TODO: cache this...
            List<string> lists = oFactory.oRobinhoodData.GetListIDs(token);

            //Get distinct filtered down stocks by lists.
            Parallel.ForEach(lists,
                new ParallelOptions() { MaxDegreeOfParallelism = 5 },
                x =>
                {
                    List<DataModels.Robinhood.Stock> stockList = RetryHelper.Execute(() => oFactory.oRobinhoodData.GetStocks(token, x)
                                    .Where(y => y.us_tradability == "tradable" &&
                                       y.open_positions > SettingsHelper.OpenPositionsMin &&
                                       y.market_cap > SettingsHelper.MarketCapMin &&
                                       !string.IsNullOrWhiteSpace(y.symbol) &&
                                       !y.symbol.Contains(".")).ToList(), 5000, 3);
                    stocks.AddRange(stockList);
                });

            return stocks?.ToList();
        }

    }
}
