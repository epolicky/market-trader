using Npgsql;

namespace MarketTrader.Common.DataModels.MarketTrader
{
    public class Indicator
    {
        public string Symbol { get; set; }

        public float? FiveAvgPriceVel { get; set; }

        public float? FiveAvgVolVel { get; set; }

        public float? FourteenAvgGain { get; set; }

        public float? FourteenAvgLoss { get; set; }

        public float? EightEma { get; set; }

        public float? TwentyEma { get; set; }

        public Indicator(NpgsqlDataReader data)
        {
            Symbol = data["symbol"]?.ToString();
            FiveAvgPriceVel = float.TryParse(data["five_avg_price_vel"]?.ToString(), out var avgPriceVel) ? avgPriceVel : (float?)null;
            FiveAvgVolVel = float.TryParse(data["five_avg_vol_vel"]?.ToString(), out var avgVolVel) ? avgVolVel : (float?)null;
            FourteenAvgGain = float.TryParse(data["fourteen_avg_gain"]?.ToString(), out var avgGain) ? avgGain : (float?)null;
            FourteenAvgLoss = float.TryParse(data["fourteen_avg_loss"]?.ToString(), out var avgLoss) ? avgLoss : (float?)null;
            EightEma = float.TryParse(data["eight_ema"]?.ToString(), out var eightEma) ? eightEma : (float?)null;
            TwentyEma = float.TryParse(data["twenty_ema"]?.ToString(), out var twentyEma) ? twentyEma : (float?)null;
        }
    }
}
