namespace MarketTrader.WorkerService.DataModels.Robinhood
{

    public class StockDetails
    {
        public StockDetail[] results { get; set; }
    }

    public class StockDetail
    {
        public string symbol { get; set; }
        public string open { get; set; }
        public string high { get; set; }
        public string low { get; set; }
        public string volume { get; set; }
        public string average_volume_2_weeks { get; set; }
        public string average_volume { get; set; }
        public string high_52_weeks { get; set; }
        public string dividend_yield { get; set; }
        public string _float { get; set; }
        public string low_52_weeks { get; set; }
        public string market_cap { get; set; }
        public string pb_ratio { get; set; }
        public string pe_ratio { get; set; }
        public string shares_outstanding { get; set; }
        public string description { get; set; }
        public string instrument { get; set; }
        public string ceo { get; set; }
        public string headquarters_city { get; set; }
        public string headquarters_state { get; set; }
        public string sector { get; set; }
        public string industry { get; set; }
        public string num_employees { get; set; }
        public string year_founded { get; set; }
    }
}