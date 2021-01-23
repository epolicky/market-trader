namespace MarketTrader.WorkerService.DataModels.Robinhood
{

    public class Instruments
    {
        public string next { get; set; }
        public string previous { get; set; }
        public Instrument[] results { get; set; }
    }

    public class Instrument
    {
        public int instrument_id { get; set; }
        public string id { get; set; }
        public string url { get; set; }
        public string quote { get; set; }
        public string fundamentals { get; set; }
        public string splits { get; set; }
        public string state { get; set; }
        public string market { get; set; }
        public string simple_name { get; set; }
        public string name { get; set; }
        public bool tradeable { get; set; }
        public string tradability { get; set; }
        public string symbol { get; set; }
        public string bloomberg_unique { get; set; }
        public string margin_initial_ratio { get; set; }
        public string maintenance_ratio { get; set; }
        public string country { get; set; }
        public string day_trade_ratio { get; set; }
        public string list_date { get; set; }
        public string min_tick_size { get; set; }
        public string type { get; set; }
        public string tradable_chain_id { get; set; }
        public string rhs_tradability { get; set; }
        public string fractional_tradability { get; set; }
        public string default_collar_fraction { get; set; }
    }
}