using AutoMapper;
using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.Helpers;
using MarketTrader.Common.Services;
using MarketTrader.WorkerService.DataModels;
using MarketTrader.WorkerService.Services;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Managers;

public class WorkerManager(RobinhoodDataManager robinhoodDataManager,
    IMapper mapper,
    RobinhoodService robinhoodService,
    PostgresService postgresService)
{
    public async Task Run(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
            await ActiveStockMarket(cancellationToken);
    }

    public async Task ActiveStockMarket(CancellationToken cancellationToken)
    {
        //var isRunning = DateTime.Now.TimeOfDay > new TimeSpan(8, 0, 0) && DateTime.Now.TimeOfDay < new TimeSpan(15, 0, 0);
        //
        //if (isRunning)
        //{
        var dictStockInfo = new Dictionary<string, DailyStockInfo>();
        var blackList = new HashSet<string>();

        //var token = await RetryHelper.ExecuteAsync(robinhoodService.GetTokenAsync, 5000);

        //if (string.IsNullOrWhiteSpace(token?.AccessToken))
        //    throw new Exception("GetToken failed.");

        var instruments = await robinhoodDataManager.GetAllInstrumentsAsync(cancellationToken);

        //await postgresService.BulkInsert<Instrument>(instruments, "instrument", cancellationToken);
        var indicators = new List<Indicator>();//await postgresService.GetIndicators();

        if (instruments.Count == 0)
        {
            LogHelper.WriteToFile("Didn't return any instruments.");
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            LogHelper.WriteToFile(DateTime.Now.ToString("HH:mm:ss"), true);

            if (DateTime.Now.TimeOfDay > new TimeSpan(8, 30, 0))
                await robinhoodDataManager.StartTrading("", instruments, indicators, dictStockInfo, blackList, cancellationToken);//token.AccessToken

            if (DateTime.Now.TimeOfDay > MarketCalendar.GetStopTime(DateTime.Today))
                break;


            await Task.Delay(TimeSpan.FromSeconds(60), cancellationToken);
        }

        Environment.Exit(0);
        //string backfillIndicatorsQuery = $"SELECT * FROM backfill_indicators(date('{DateTime.Today:yyyy-MM-dd}'), date('{DateTime.Today:yyyy-MM-dd}'))";
        //postgresService.Execute(backfillIndicatorsQuery);
        //}
        //else
        //    await Task.Delay(300000, cancellationToken); //Wait 5 minutes
    }
}