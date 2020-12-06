using System.Collections.Generic;

namespace MarketTrader.WorkerService.DataModels.YahooFinance
{
    public class HistoricalData
    {
        public List<Price> prices { get; set; }
        public bool isPending { get; set; }
        public string firstTradeDate { get; set; }
        public string id { get; set; }
        public TimeZone timeZone { get; set; }
    }

    public class Price
    {
        public string date { get; set; }
        public double open { get; set; }
        public double high { get; set; }
        public double low { get; set; }
        public double close { get; set; }
        public long volume { get; set; }
        public double adjclose { get; set; }
    }

    public class TimeZone
    {
        public string gmtOffset { get; set; }
    }
}