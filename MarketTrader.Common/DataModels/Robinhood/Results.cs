// using System;
//
// namespace MarketTrader.Common.DataModels.Robinhood
// {
//
//     public class StockResult
//     {
//         public Stock[] results { get; set; }
//     }
//
//     public class Stock
//     {
//         public DateTime created_at { get; set; }
//         public string id { get; set; }
//         public string list_id { get; set; }
//         public string object_id { get; set; }
//         public string object_type { get; set; }
//         public string owner_type { get; set; }
//         public DateTime updated_at { get; set; }
//         public string weight { get; set; }
//         public long? market_cap { get; set; }
//         public string name { get; set; }
//         public int open_positions { get; set; }
//         public string symbol { get; set; }
//         public string uk_tradability { get; set; }
//         public string us_tradability { get; set; }
//         public string state { get; set; }
//         public float one_day_dollar_change { get; set; }
//         public float one_day_percent_change { get; set; }
//         public float one_day_rolling_dollar_change { get; set; }
//         public float one_day_rolling_percent_change { get; set; }
//         public float price { get; set; }
//         public bool holdings { get; set; }
//     }
// }