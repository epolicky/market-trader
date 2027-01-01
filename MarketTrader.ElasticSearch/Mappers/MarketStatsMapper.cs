using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.ElasticSearch.Models;

namespace MarketTrader.ElasticSearch.Mappers
{
    public static class MarketStatsMapper
    {
        public static EsMarketStats ToEsMarketStats(MarketStats stats) => new()
        {
            AskSize = stats.AskSize,
            AverageVolume = stats.AverageVolume,
            AvgPriceVel = stats.AvgPriceVel,
            AvgVolVel = stats.AvgVolVel,
            BidPrice = stats.BidPrice,
            BidSize = stats.BidSize,
            CumPriceAcceleration = stats.CumPriceAcceleration,
            CumPriceVel = stats.CumPriceVel,
            CumVolAcc = stats.CumVolAcc,
            CumVolAccAvg = stats.CumVolAccAvg,
            CumVolVel = stats.CumVolVel,
            EightEmaDiff = stats.EightEmaDiff,
            EightEmaTwentyEmaDiff = stats.EightEmaTwentyEmaDiff,
            FinalGains = stats.FinalGains,
            MarketCap = stats.MarketCap,
            NoVolChangeCount = stats.NoVolChangeCount,
            PriceAcceleration = stats.PriceAcceleration,
            PricePercentIncreaseAtOpen = stats.PricePercentIncreaseAtOpen,
            PriceVel = stats.PriceVel,
            Rsi = stats.Rsi,
            S = stats.S,
            Symbol = stats.Symbol,
            TwentyEmaDiff = stats.TwentyEmaDiff,
            UpdatedAtDate = stats.UpdatedAt,
            UpdatedAtTime = stats.UpdatedAt,
            Vol = stats.Vol,
            VolAcc = stats.VolAcc,
            VolChange = stats.VolChange,
            VolVel = stats.VolVel,
            VwapDiff = stats.VwapDiff
        };
    }
}
