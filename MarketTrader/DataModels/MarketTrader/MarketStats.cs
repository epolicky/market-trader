using Npgsql;
using System;

namespace MarketTrader.WorkerService.DataModels.MarketTrader
{
    public class MarketStats(NpgsqlDataReader data)
    {
        public int? AskSize { get; set; } = int.TryParse(data["asksize"]?.ToString(), out var askSize) ? askSize : (int?)null;
        public int? AverageVolume { get; set; } = int.TryParse(data["average_volume"]?.ToString(), out var averageVolume) ? averageVolume : (int?)null;
        public double? AvgPriceVel { get; set; } = double.TryParse(data["avgpricevel"]?.ToString(), out var avgPriceVel) ? avgPriceVel : (double?)null;
        public double? AvgVolVel { get; set; } = double.TryParse(data["avgvolvel"]?.ToString(), out var avgVolVel) ? avgVolVel : (double?)null;
        public float? BidPrice { get; set; } = float.TryParse(data["bidprice"]?.ToString(), out var bidPrice) ? bidPrice : (float?)null;
        public int? BidSize { get; set; } = int.TryParse(data["bidsize"]?.ToString(), out var bidSize) ? bidSize : (int?)null;
        public double? CumPriceAcceleration { get; set; } = double.TryParse(data["cumpriceacc"]?.ToString(), out var cumPriceAcceleration) ? cumPriceAcceleration : (double?)null;
        public double? CumPriceChangeOverAvg { get; set; }
        public double? CumPriceVel { get; set; } = double.TryParse(data["cumpricevel"]?.ToString(), out var cumPriceVel) ? cumPriceVel : (double?)null;
        public double? CumVolAcc { get; set; } = double.TryParse(data["cumvolacc"]?.ToString(), out var cumVolAcc) ? cumVolAcc : (double?)null;
        public double? CumVolAccAvg { get; set; } = double.TryParse(data["cumvolaccavg"]?.ToString(), out var cumVolAccAvg) ? cumVolAccAvg : (double?)null;
        public double? CumVolumeChangeOverAvg { get; set; }
        public long? CumVolVel { get; set; } = long.TryParse(data["cumvolvel"]?.ToString(), out var cumVolVel) ? cumVolVel : (long?)null;
        public double? EightEmaDiff { get; set; } = double.TryParse(data["eightemadiff"]?.ToString(), out var eightEmaDiff) ? eightEmaDiff : (double?)null;
        public double? EightEmaTwentyEmaDiff { get; set; } = double.TryParse(data["eightematwentyemadiff"]?.ToString(), out var eightEmaTwentyEmaDiff) ? eightEmaTwentyEmaDiff : (double?)null;
        public double? FinalGains { get; set; } = double.TryParse(data["finalgains"]?.ToString(), out var finalGains) ? finalGains : (double?)null;
        public long? MarketCap { get; set; } = long.TryParse(data["market_cap"]?.ToString(), out var marketCap) ? marketCap : (long?)null;
        public long? NoVolChangeCount { get; set; } = long.TryParse(data["novolchangecount"]?.ToString(), out var noVolChangeCount) ? noVolChangeCount : (long?)null;
        public double? PriceAcceleration { get; set; } = double.TryParse(data["priceacc"]?.ToString(), out var priceAcceleration) ? priceAcceleration : (double?)null;
        public double? PriceChangeOverAvg { get; set; }
        public double? PricePercentIncreaseAtOpen { get; set; } = double.TryParse(data["pricepercentincreaseatopen"]?.ToString(), out var pricePercentIncreaseAtOpen) ? pricePercentIncreaseAtOpen : (double?)null;
        public double? PriceVel { get; set; } = double.TryParse(data["pricevel"]?.ToString(), out var priceVel) ? priceVel : (double?)null;
        public double? Rsi { get; set; } = double.TryParse(data["rsi"]?.ToString(), out var rsi) ? rsi : (double?)null;
        public int? S { get; set; } = int.TryParse(data["s"]?.ToString(), out var s) ? s : (int?)null;
        public string Symbol { get; set; } = data["symbol"]?.ToString();
        public double? TwentyEmaDiff { get; set; } = double.TryParse(data["twentyemadiff"]?.ToString(), out var twentyEmaDiff) ? twentyEmaDiff : (double?)null;
        public DateTime? UpdatedAt { get; set; } = DateTime.TryParse(data["updated_at"]?.ToString(), out var updatedAt) ? updatedAt : (DateTime?)null;
        public int? Vol { get; set; } = int.TryParse(data["vol"]?.ToString(), out var vol) ? vol : (int?)null;
        public double? VolAcc { get; set; } = double.TryParse(data["volacc"]?.ToString(), out var volAcc) ? volAcc : (double?)null;
        public int? VolChange { get; set; } = int.TryParse(data["volchange"]?.ToString(), out var volChange) ? volChange : (int?)null;
        public double? VolumeChangeOverAvg { get; set; }
        public int? VolVel { get; set; } = int.TryParse(data["volvel"]?.ToString(), out var volVel) ? volVel : (int?)null;
        public double? VwapDiff { get; set; } = double.TryParse(data["vwapdiff"]?.ToString(), out var vwapDiff) ? vwapDiff : (double?)null;
    }
}
