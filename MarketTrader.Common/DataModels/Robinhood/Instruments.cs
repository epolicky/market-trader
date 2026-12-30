using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood
{

    public class Instruments
    {
        [JsonPropertyName("next")]
        public required string Next { get; set; }
        //public string previous { get; set; }
        [JsonPropertyName("results")]
        public required Instrument[] Results { get; set; }
    }

    public class Instrument
    {
        // public int instrument_id { get; set; }
        // public string id { get; set; }
        [JsonPropertyName("url")]
        public required string Url { get; set; }
        // public string quote { get; set; }
        // public string fundamentals { get; set; }
        // public string splits { get; set; }
        [JsonPropertyName("state")]
        public required string State { get; set; }
        // public string market { get; set; }
        // public string simple_name { get; set; }
        // public string name { get; set; }
        [JsonPropertyName("tradeable")]
        public required bool Tradeable { get; set; }
        [JsonPropertyName("tradability")]
        public required string Tradability { get; set; }
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }
        // public string bloomberg_unique { get; set; }
        // public string margin_initial_ratio { get; set; }
        // public string maintenance_ratio { get; set; }
        // public string country { get; set; }
        // public string day_trade_ratio { get; set; }
        // public string list_date { get; set; }
        // public string min_tick_size { get; set; }
        [JsonPropertyName("type")]
        public required string Type { get; set; }
        // public string tradable_chain_id { get; set; }
        // public string rhs_tradability { get; set; }
        // public string fractional_tradability { get; set; }
        // public string default_collar_fraction { get; set; }
    }
}