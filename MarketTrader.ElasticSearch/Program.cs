// See https://aka.ms/new-console-template for more information
using AutoMapper;
using MarketTrader.Common.Configurations;
using MarketTrader.Common.MappingProfiles;
using MarketTrader.Common.Models;
using MarketTrader.Common.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nest;

IConfiguration config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .AddEnvironmentVariables()
    .Build();

using IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((_, services) =>
        services.AddScoped(x => Options.Create(config.GetSection(PostgresConfiguration.SectionName).Get<PostgresConfiguration>()))
        .AddTransient<PostgresService>()
        .AddSingleton(x => new MapperConfiguration(y =>
        {
            y.AddProfile<MarketStatsMappingProfile>();
        }).CreateMapper()))
    .Build();

var serviceProvider = host.Services.CreateScope().ServiceProvider;

var _mapper = serviceProvider.GetRequiredService<IMapper>();
var postgresService = serviceProvider.GetRequiredService<PostgresService>(); ;

var settings = new ConnectionSettings(new Uri("https://localhost:9200"))
.CertificateFingerprint("3C:B9:25:48:C3:E0:4A:CA:9A:DC:4A:E9:45:45:BE:91:D9:32:5A:2B:F4:B6:8D:10:87:3A:46:EE:7D:10:02:4B")
.BasicAuthentication(config["Elasticsearch:Username"], config["Elasticsearch:Password"])
.DeadTimeout(TimeSpan.FromSeconds(300))
.DefaultIndex("marketstats_2022_12_02");
var client = new ElasticClient(settings);

var marketStats = postgresService.GetMarketStats("2022-12-19", "2022-12-19");

var esMarketStats = _mapper.Map<List<EsMarketStats>>(marketStats);

var batchSize = 50000;
var iterations = (esMarketStats.Count / batchSize) + 1;

for (int i = 0; i < iterations; i++)
{
    var response = await client.IndexManyAsync(esMarketStats.Skip(i * batchSize).Take(batchSize).ToList());

    if (response.Errors)
    {
        var test = "";
    }
}


var test2 = "";