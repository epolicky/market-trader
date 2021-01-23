using System;

namespace MarketTrader.WorkerService.DataModels.Robinhood
{

    public class Quotes
    {
        public Quote[] results { get; set; }
    }

    public class Quote
    {
        public float ask_price { get; set; }
        public int ask_size { get; set; }
        public float bid_price { get; set; }
        public int bid_size { get; set; }
        public float last_trade_price { get; set; }
        public float? last_extended_hours_trade_price { get; set; }
        public float previous_close { get; set; }
        public float adjusted_previous_close { get; set; }
        public string symbol { get; set; }
        public DateTime updated_at { get; set; }
    }
}