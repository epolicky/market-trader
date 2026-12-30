using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood;

public class Quotes
{
    [JsonPropertyName("results")]
    public required Quote[] Results { get; set; }
}

public class Quote
{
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
    [JsonPropertyName("adjusted_previous_close")]
    public float AdjustedPreviousClose { get; set; }
    [JsonPropertyName("symbol")]
    public required string Symbol { get; set; }
    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }
}