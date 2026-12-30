using System.Text.Json.Serialization;

namespace MarketTrader.Common.DataModels.Robinhood
{
    public class Order
    {
        // public string id { get; set; }
        // public string ref_id { get; set; }
        // public string url { get; set; }
        // public string account { get; set; }
        // public string position { get; set; }
        // public string cancel { get; set; }
        // public string instrument { get; set; }
        // public string cumulative_quantity { get; set; }
        [JsonPropertyName("average_price")]
        public double? AveragePrice { get; set; }
        // public string fees { get; set; }
        // public string state { get; set; }
        // public string type { get; set; }
        // public string side { get; set; }
        // public string time_in_force { get; set; }
        // public string trigger { get; set; }
        // public string price { get; set; }
        // public double? stop_price { get; set; }
        // public string quantity { get; set; }
        // public string reject_reason { get; set; }
        // public DateTime created_at { get; set; }
        // public DateTime updated_at { get; set; }
        // public DateTime last_transaction_at { get; set; }
        // public object[] executions { get; set; }
        // public bool extended_hours { get; set; }
        // public bool override_dtbp_checks { get; set; }
        // public bool override_day_trade_checks { get; set; }
        // public string response_category { get; set; }
        // public string stop_triggered_at { get; set; }
        // public string last_trail_price { get; set; }
        // public string last_trail_price_updated_at { get; set; }
        // public string dollar_based_amount { get; set; }
        // public Total_Notional total_notional { get; set; }
        // public string investment_schedule_id { get; set; }
    }

    // public class Total_Notional
    // {
    //     public string amount { get; set; }
    //     public string currency_code { get; set; }
    //     public string currency_id { get; set; }
    // }
}