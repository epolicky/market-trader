using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood;

public class StockDetails
{
    [JsonPropertyName("results")]
    public required StockDetail[] Results { get; set; }
}

public class StockDetail
{
    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }
    [JsonPropertyName("open")]
    public decimal? Open { get; set; }
    [JsonPropertyName("high")]
    public decimal? High { get; set; }
    [JsonPropertyName("low")]
    public decimal? Low { get; set; }
    [JsonPropertyName("volume")]
    public decimal Volume { get; set; }
    [JsonPropertyName("average_volume_2_weeks")]
    public double? AverageVolume2Weeks { get; set; }
    [JsonPropertyName("average_volume")]
    public double? AverageVolume { get; set; }
    [JsonPropertyName("high_52_weeks")]
    public decimal? High52Weeks { get; set; }
    [JsonPropertyName("low_52_weeks")]
    public decimal? Low52Weeks { get; set; }
    [JsonPropertyName("market_cap")]
    public double? MarketCap { get; set; }
    [JsonPropertyName("pb_ratio")]
    public decimal? PbRatio { get; set; }
    [JsonPropertyName("pe_ratio")]
    public decimal? PeRatio { get; set; }
    [JsonPropertyName("shares_outstanding")]
    public double? SharesOutstanding { get; set; }
    [JsonPropertyName("instrument")]
    public required string Instrument { get; set; }
    [JsonPropertyName("sector")]
    public required string Sector { get; set; }
    [JsonPropertyName("industry")]
    public required string Industry { get; set; }
    [JsonPropertyName("num_employees")]
    public int? NumEmployees { get; set; }
}