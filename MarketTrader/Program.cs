using AutoMapper;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.Common.Helpers;
using MarketTrader.Common.MappingProfiles;
using MarketTrader.Common.Services;
using MarketTrader.WorkerService.Managers;
using MarketTrader.WorkerService.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using System;
using System.Reflection;

namespace MarketTrader.WorkerService
{
    public abstract class Program
    {
        public static void Main(string[] args)
        {
            if (MarketCalendar.IsMarketHoliday(DateTime.Today))
            {
                LogHelper.WriteToFile($"{DateTime.Today:yyyy-MM-dd} is a market holiday. Not running.");
                return;
            }

            CreateHostBuilder(args).Build().Run();
        }

        private static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseWindowsService()
                .ConfigureServices((hostContext, services) =>
                {
                    hostContext.Configuration.GetSection("AppSettings").Bind(AppSettings.Default);
                    services.AddMemoryCache();
                    services.AddHostedService<Worker>();
                    services.AddHttpClient();

                    var config = hostContext.Configuration;
                    services.AddScoped(x =>
                    {
                        return Options.Create(config.GetSection(RobinhoodConfiguration.SectionName).Get<RobinhoodConfiguration>());
                    });

                    var postgresConfig = Options.Create(config.GetSection(PostgresConfiguration.SectionName).Get<PostgresConfiguration>());
                    services.AddNpgsqlDataSource(postgresConfig.Value.ConnectionString);

                    var dataSourceBuilder = new NpgsqlDataSourceBuilder(postgresConfig.Value.ConnectionString);
                    dataSourceBuilder.MapComposite<Instrument>("public.instrument");
                    services.AddTransient(x =>
                    {
                        return dataSourceBuilder.Build();
                    });

                    services.AddSingleton(new MapperConfiguration(mc =>
                    {
                        mc.AddProfile<StockHistoryMappingProfile>();
                        mc.AddProfile<MarketStatsMappingProfile>();
                    }).CreateMapper());

                    services.AddTransient<WorkerManager>();
                    services.AddTransient<RobinhoodDataManager>();
                    services.AddTransient<RobinhoodService>();
                    services.AddTransient<PostgresService>();

                    services.Configure<HostOptions>(option =>
                    {
                        option.ShutdownTimeout = System.TimeSpan.FromSeconds(300);
                    });
                }).ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddConsole();
                });
    }

    internal abstract class MyAppData
    {
        public static IConfiguration Configuration => new ConfigurationBuilder().AddJsonFile("appsettings.json").AddUserSecrets(Assembly.GetExecutingAssembly()).Build();
    }
}