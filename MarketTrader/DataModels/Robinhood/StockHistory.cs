using System;

namespace MarketTrader.WorkerService.DataModels.Robinhood
{
    public class StockHistory
    {
        public string symbol { get; set; }
        public float? open { get; set; }
        public float? high { get; set; }
        public float? low { get; set; }
        public double volume { get; set; }
        public double? average_volume_2_weeks { get; set; }
        public double? average_volume { get; set; }
        public float? high_52_weeks { get; set; }
        public float? low_52_weeks { get; set; }
        public double? market_cap { get; set; }
        public float? pb_ratio { get; set; }
        public float? pe_ratio { get; set; }
        public double? shares_outstanding { get; set; }
        public string instrument { get; set; }
        public string sector { get; set; }
        public string industry { get; set; }
        public int? num_employees { get; set; }
        public float ask_price { get; set; }
        public int ask_size { get; set; }
        public float bid_price { get; set; }
        public int bid_size { get; set; }
        public float last_trade_price { get; set; }
        public float? last_extended_hours_trade_price { get; set; }
        public float previous_close { get; set; }
        public float adjusted_previous_close { get; set; }
        public DateTime updated_at { get; set; }
    }
}