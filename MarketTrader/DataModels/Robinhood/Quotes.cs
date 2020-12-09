using System;

namespace MarketTrader.WorkerService.DataModels.Robinhood
{

    public class Quotes
    {
        public Quote[] results { get; set; }
    }

    public class Quote
    {
        public string ask_price { get; set; }
        public int ask_size { get; set; }
        public string bid_price { get; set; }
        public int bid_size { get; set; }
        public string last_trade_price { get; set; }
        public string last_extended_hours_trade_price { get; set; }
        public string previous_close { get; set; }
        public string adjusted_previous_close { get; set; }
        public string previous_close_date { get; set; }
        public string symbol { get; set; }
        public bool trading_halted { get; set; }
        public bool has_traded { get; set; }
        public string last_trade_price_source { get; set; }
        public DateTime updated_at { get; set; }
        public string instrument { get; set; }
    }
}