using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.DataModels.Robinhood;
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
    RobinhoodService robinhoodService,
    PostgresService postgresService,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan MarketOpen = new(8, 30, 0);
    private static readonly TimeSpan RoundInterval = TimeSpan.FromMinutes(1);

    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    public async Task Run(CancellationToken cancellationToken)
    {
        await ActiveStockMarket(cancellationToken);
        Environment.Exit(0);
    }

    /// <summary>
    /// Saves prices once a minute until the stop time. A round that fails is logged and the next one still runs,
    /// so an outage only costs the minutes it lasts.
    /// </summary>
    public async Task ActiveStockMarket(CancellationToken cancellationToken)
    {
        var dictStockInfo = new Dictionary<string, DailyStockInfo>();
        var blackList = new HashSet<string>();
        var instruments = new List<Instrument>();
        var indicators = new List<Indicator>();//await postgresService.GetIndicators();

        var start = timeProvider.GetTimestamp();
        var round = 0L;

        while (!cancellationToken.IsCancellationRequested)
        {
            LogHelper.WriteToFile(Now.ToString("HH:mm:ss"), true);

            try
            {
                if (instruments.Count == 0)
                {
                    instruments = await robinhoodDataManager.GetAllInstrumentsAsync(cancellationToken);

                    if (instruments.Count == 0)
                        LogHelper.WriteToFile($"{Now:yyyy-MM-dd HH:mm:ss} Robinhood returned no stocks. Trying again in a minute.");
                }

                if (instruments.Count > 0 && Now.TimeOfDay > MarketOpen)
                    await robinhoodDataManager.StartTrading("", instruments, indicators, dictStockInfo, blackList, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                LogHelper.WriteToFile($"{Now:yyyy-MM-dd HH:mm:ss} Round failed. Trying again in a minute - {ex}");
            }

            if (Now.TimeOfDay > MarketCalendar.GetStopTime(Now.Date))
                break;

            // Rounds start on a fixed one-minute schedule, however long each one takes.
            // After a round that runs over, the next starts right away and then rejoins the schedule.
            round++;
            var untilNext = round * RoundInterval - timeProvider.GetElapsedTime(start);

            if (untilNext > TimeSpan.Zero)
                await Task.Delay(untilNext, timeProvider, cancellationToken);
            else
                round = (long)(timeProvider.GetElapsedTime(start) / RoundInterval);
        }
    }
}