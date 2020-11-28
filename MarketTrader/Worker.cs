using MarketTrader.WorkerService.DataModels;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IHostApplicationLifetime _appLifeTime;
        private readonly IMemoryCache cacheHelper;

        public Worker(IMemoryCache cacheHelper, IHostApplicationLifetime appLifeTime, ILogger<Worker> logger)
        {
            this.cacheHelper = cacheHelper;
            this._appLifeTime = appLifeTime;
            this._logger = logger;
        }

        private Factory _oFactory;
        private Factory oFactory
        {
            get
            {
                if (_oFactory is null)
                    _oFactory = new Factory(cacheHelper);

                return _oFactory;
            }
        }

        private void OnStopping()
        {
            _logger.LogInformation("Stopping");
        }
        private void OnStopped()
        {
            _logger.LogInformation("Stopped");
        }
        private void OnStarted()
        {
            _logger.LogInformation("Started");
        }

        protected async override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _appLifeTime.ApplicationStopping.Register(OnStopping);
            _appLifeTime.ApplicationStopped.Register(OnStopped);
            _appLifeTime.ApplicationStarted.Register(OnStarted);

            await Task.Run(() =>
            {
                var dictStockValues = new Dictionary<string, float>();
                while (!stoppingToken.IsCancellationRequested)
                {
                    //if (DateTime.UtcNow.TimeOfDay > new TimeSpan(15, 0, 0) && DateTime.UtcNow.TimeOfDay < new TimeSpan(20, 30, 0))
                    //{
                    //Get an auth token
                    Token token = oFactory.oRobinhoodData.GetToken();

                    if (!string.IsNullOrWhiteSpace(token?.access_token))
                    {
                        //Get stocks
                        List<Results> stocks = oFactory.oRobinhoodData.GetStocks(token.access_token);

                        Parallel.ForEach(stocks,
                            new ParallelOptions() { MaxDegreeOfParallelism = 1 },
                            x =>
                            {
                                //if(x.one_day_percent_change > 10)
                                //    _logger.LogInformation($"{x.symbol} - {x.one_day_percent_change}");


                                //Check if value increased by at least5%
                                if (dictStockValues.ContainsKey(x.name))
                                {
                                    if (1 - (dictStockValues[x.name] / x.price) > .05)
                                    {
                                        //Buy
                                        //_logger.LogInformation("Buy");
                                        _logger.LogInformation($"Bought {x.name} at {x.price} after jumping from {dictStockValues[x.name]}");
                                    }

                                    dictStockValues[x.name] = x.price;
                                }
                                else
                                    dictStockValues.Add(x.name, x.price);
                            });
                    }
                    //}
                    Task.Delay(60000, stoppingToken).Wait();
                }
            });
        }
    }
}