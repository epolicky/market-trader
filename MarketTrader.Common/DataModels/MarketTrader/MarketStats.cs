using Npgsql;

namespace MarketTrader.Common.DataModels.MarketTrader
{
    public class MarketStats
    {
        public int? AskSize { get; set; }
        public int? AverageVolume { get; set; }
        public double? AvgPriceVel { get; set; }
        public double? AvgVolVel { get; set; }
        public float? BidPrice { get; set; }
        public int? BidSize { get; set; }
        public double? CumPriceAcceleration { get; set; }
        public double? CumPriceChangeOverAvg { get; set; }
        public double? CumPriceVel { get; set; }
        public double? CumVolAcc { get; set; }
        public double? CumVolAccAvg { get; set; }
        public double? CumVolumeChangeOverAvg { get; set; }
        public long? CumVolVel { get; set; }
        public double? EightEmaDiff { get; set; }
        public double? EightEmaTwentyEmaDiff { get; set; }
        public double? FinalGains { get; set; }
        public long? MarketCap { get; set; }
        public long? NoVolChangeCount { get; set; }
        public double? PriceAcceleration { get; set; }
        public double? PriceChangeOverAvg { get; set; }
        public double? PricePercentIncreaseAtOpen { get; set; }
        public double? PriceVel { get; set; }
        public double? Rsi { get; set; }
        public int? S { get; set; }
        public string Symbol { get; set; }
        public double? TwentyEmaDiff { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int? Vol { get; set; }
        public double? VolAcc { get; set; }
        public int? VolChange { get; set; }
        public double? VolumeChangeOverAvg { get; set; }
        public int? VolVel { get; set; }
        public double? VwapDiff { get; set; }

        public MarketStats(NpgsqlDataReader data)
        {
            AskSize = int.TryParse(data["asksize"]?.ToString(), out var askSize) ? askSize : (int?)null;
            AverageVolume = int.TryParse(data["average_volume"]?.ToString(), out var averageVolume) ? averageVolume : (int?)null;
            AvgPriceVel = double.TryParse(data["avgpricevel"]?.ToString(), out var avgPriceVel) ? avgPriceVel : (double?)null;
            AvgVolVel = double.TryParse(data["avgvolvel"]?.ToString(), out var avgVolVel) ? avgVolVel : (double?)null;
            BidPrice = float.TryParse(data["bidprice"]?.ToString(), out var bidPrice) ? bidPrice : (float?)null;
            BidSize = int.TryParse(data["bidsize"]?.ToString(), out var bidSize) ? bidSize : (int?)null;
            CumPriceAcceleration = double.TryParse(data["cumpriceacc"]?.ToString(), out var cumPriceAcceleration) ? cumPriceAcceleration : (double?)null;
            //CumPriceChangeOverAvg = double.TryParse(data["cumpricechangeoveravg"]?.ToString(), out var cumPriceChangeOverAvg) ? cumPriceChangeOverAvg : (double?)null;
            CumPriceVel = double.TryParse(data["cumpricevel"]?.ToString(), out var cumPriceVel) ? cumPriceVel : (double?)null;
            CumVolAcc = double.TryParse(data["cumvolacc"]?.ToString(), out var cumVolAcc) ? cumVolAcc : (double?)null;
            CumVolAccAvg = double.TryParse(data["cumvolaccavg"]?.ToString(), out var cumVolAccAvg) ? cumVolAccAvg : (double?)null;
            //CumVolumeChangeOverAvg = double.TryParse(data["cumvolumechangeoveravg"]?.ToString(), out var cumVolumeChangeOverAvg) ? cumVolumeChangeOverAvg : (double?)null;
            CumVolVel = long.TryParse(data["cumvolvel"]?.ToString(), out var cumVolVel) ? cumVolVel : (long?)null;
            EightEmaDiff = double.TryParse(data["eightemadiff"]?.ToString(), out var eightEmaDiff) ? eightEmaDiff : (double?)null;
            EightEmaTwentyEmaDiff = double.TryParse(data["eightematwentyemadiff"]?.ToString(), out var eightEmaTwentyEmaDiff) ? eightEmaTwentyEmaDiff : (double?)null;
            FinalGains = double.TryParse(data["finalgains"]?.ToString(), out var finalGains) ? finalGains : (double?)null;
            MarketCap = long.TryParse(data["market_cap"]?.ToString(), out var marketCap) ? marketCap : (long?)null;
            NoVolChangeCount = long.TryParse(data["novolchangecount"]?.ToString(), out var noVolChangeCount) ? noVolChangeCount : (long?)null;
            PriceAcceleration = double.TryParse(data["priceacc"]?.ToString(), out var priceAcceleration) ? priceAcceleration : (double?)null;
            //PriceChangeOverAvg = double.TryParse(data["pricechangeoveravg"]?.ToString(), out var priceChangeOverAvg) ? priceChangeOverAvg : (double?)null;
            PricePercentIncreaseAtOpen = double.TryParse(data["pricepercentincreaseatopen"]?.ToString(), out var pricePercentIncreaseAtOpen) ? pricePercentIncreaseAtOpen : (double?)null;
            PriceVel = double.TryParse(data["pricevel"]?.ToString(), out var priceVel) ? priceVel : (double?)null;
            Rsi = double.TryParse(data["rsi"]?.ToString(), out var rsi) ? rsi : (double?)null;
            S = int.TryParse(data["s"]?.ToString(), out var s) ? s : (int?)null;
            Symbol = data["symbol"]?.ToString();
            TwentyEmaDiff = double.TryParse(data["twentyemadiff"]?.ToString(), out var twentyEmaDiff) ? twentyEmaDiff : (double?)null;
            UpdatedAt = DateTime.TryParse(data["updated_at"]?.ToString(), out var updatedAt) ? updatedAt : (DateTime?)null;
            Vol = int.TryParse(data["vol"]?.ToString(), out var vol) ? vol : (int?)null;
            VolAcc = double.TryParse(data["volacc"]?.ToString(), out var volAcc) ? volAcc : (double?)null;
            VolChange = int.TryParse(data["volchange"]?.ToString(), out var volChange) ? volChange : (int?)null;
            //VolumeChangeOverAvg = double.TryParse(data["volumechangeoveravg"]?.ToString(), out var volumeChangeOverAvg) ? volumeChangeOverAvg : (double?)null;
            VolVel = int.TryParse(data["volvel"]?.ToString(), out var volVel) ? volVel : (int?)null;
            VwapDiff = double.TryParse(data["vwapdiff"]?.ToString(), out var vwapDiff) ? vwapDiff : (double?)null;
        }
    }
}
