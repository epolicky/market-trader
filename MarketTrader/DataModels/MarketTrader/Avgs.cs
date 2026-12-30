using MarketTrader.WorkerService.Helpers;
using System.Data;

namespace MarketTrader.WorkerService.DataModels.MarketTrader
{
    public class Avgs(IDataRecord data)
    {
        public string Symbol { get; set; } = data["symbol"]?.ToString();
        public double? AvgPriceChangePerSecond { get; set; } = double.TryParse(data["avgpricechangepersecond"]?.ToString(), out var avgPriceChangePerSecond)
                ? avgPriceChangePerSecond
                : (double?)null;
        public double? AvgVolumeChangePerSecond { get; set; } = double.TryParse(data["avgvolumechangepersecond"]?.ToString(), out var avgVolumeChangePerSecond)
                ? avgVolumeChangePerSecond
                : (double?)null;
    }
}