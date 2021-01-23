using AutoMapper;
using MarketTrader.WorkerService.Helpers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService
{
    public class Worker : BackgroundService
    {
        private readonly IHostApplicationLifetime _appLifeTime;
        private readonly IMemoryCache cacheHelper;
        private readonly IMapper mapper;

        public Worker(IMemoryCache cacheHelper, IHostApplicationLifetime appLifeTime, IMapper mapper)
        {
            this.cacheHelper = cacheHelper;
            this._appLifeTime = appLifeTime;
            this.mapper = mapper;
        }

        private Factory _oFactory;
        private Factory oFactory
        {
            get
            {
                if (_oFactory is null)
                    _oFactory = new Factory(cacheHelper, mapper);

                return _oFactory;
            }
        }

        private void OnStopping()
        {
            LogHelper.WriteToFile($"Stopping");
        }
        private void OnStopped()
        {
            LogHelper.WriteToFile($"Stopped");
        }
        private void OnStarted()
        {
            LogHelper.WriteToFile($"Started");
        }

        protected async override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _appLifeTime.ApplicationStopping.Register(OnStopping);
            _appLifeTime.ApplicationStopped.Register(OnStopped);
            _appLifeTime.ApplicationStarted.Register(OnStarted);

            await Task.Run(async () =>
            {
                try
                {
                    await oFactory.oWorkerManager.Run(stoppingToken);
                }
                catch (Exception ex)
                {
                    LogHelper.WriteToFile($"Service broke - {ex.ToString()}");
                }
            });
        }
    }
}