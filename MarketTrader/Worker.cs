using MarketTrader.Common.Helpers;
using MarketTrader.WorkerService.Managers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService;

public class Worker(IServiceProvider services, IHostApplicationLifetime appLifeTime) : BackgroundService
{
    private static void OnStopping()
    {
        LogHelper.WriteToFile("Stopping");
    }

    private static void OnStopped()
    {
        LogHelper.WriteToFile("Stopped");
    }

    private static void OnStarted()
    {
        LogHelper.WriteToFile("Started");
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        appLifeTime.ApplicationStopping.Register(OnStopping);
        appLifeTime.ApplicationStopped.Register(OnStopped);
        appLifeTime.ApplicationStarted.Register(OnStarted);

        await Task.Run(async () =>
        {
            try
            {
                using var scope = services.CreateScope();
                var scopedProcessingService = scope.ServiceProvider.GetRequiredService<WorkerManager>();

                await scopedProcessingService.Run(cancellationToken);
            }
            catch (Exception ex)
            {
                LogHelper.WriteToFile($"Service broke - {ex}");
            }
        }, cancellationToken);
    }
}