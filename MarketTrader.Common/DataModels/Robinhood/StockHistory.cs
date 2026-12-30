using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood
{
    public class StockHistory
    {
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }
        [JsonPropertyName("open")]
        public float? Open { get; set; }
        [JsonPropertyName("high")]
        public float? High { get; set; }
        [JsonPropertyName("low")]
        public float? Low { get; set; }
        [JsonPropertyName("volume")]
        public float Volume { get; set; }
        //[JsonPropertyName("average_volume_2_weeks")]
        //public double? average_volume_2_weeks { get; set; }
        [JsonPropertyName("average_volume")]
        public double? AverageVolume { get; set; }
        [JsonPropertyName("high_52_weeks")]
        public float? High52Weeks { get; set; }
        [JsonPropertyName("low_52_weeks")]
        public float? Low52Weeks { get; set; }
        [JsonPropertyName("market_cap")]
        public double? MarketCap { get; set; }
        //[JsonPropertyName("pb_ratio")]
        //public float? pb_ratio { get; set; }
        //[JsonPropertyName("pe_ratio")]
        //public float? pe_ratio { get; set; }
        //[JsonPropertyName("shares_outstanding")]
        //public double? shares_outstanding { get; set; }
        //[JsonPropertyName("instrument")]
        //public string instrument { get; set; }
        //[JsonPropertyName("sector")]
        //public string sector { get; set; }
        //[JsonPropertyName("industry")]
        //public string industry { get; set; }
        //[JsonPropertyName("num_employees")]
        //public int? num_employees { get; set; }
        [JsonPropertyName("ask_price")]
        public float AskPrice { get; set; }
        [JsonPropertyName("ask_size")]
        public int AskSize { get; set; }
        [JsonPropertyName("bid_price")]
        public float BidPrice { get; set; }
        [JsonPropertyName("bid_size")]
        public int BidSize { get; set; }
        [JsonPropertyName("last_trade_price")]
        public float LastTradePrice { get; set; }
        [JsonPropertyName("last_extended_hours_trade_price")]
        public float? LastExtendedHoursTradePrice { get; set; }
        [JsonPropertyName("previous_close")]
        public float PreviousClose { get; set; }
        //[JsonPropertyName("adjusted_previous_close")]
        //public float AdjustedPreviousClose { get; set; }
        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }
}