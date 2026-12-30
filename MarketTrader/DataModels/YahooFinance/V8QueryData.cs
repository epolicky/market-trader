// namespace MarketTrader.WorkerService.DataModels.YahooFinance
// {
//     public class V8QueryData
//     {
//         public Chart chart { get; set; }
//     }
//
//     public class Chart
//     {
//         public Result[] result { get; set; }
//         public string error { get; set; }
//     }
//
//     public class Result
//     {
//         public Meta meta { get; set; }
//         public int[] timestamp { get; set; }
//         public Indicators indicators { get; set; }
//     }
//
//     public class Meta
//     {
//         public string currency { get; set; }
//         public string symbol { get; set; }
//         public string exchangeName { get; set; }
//         public string instrumentType { get; set; }
//         public string firstTradeDate { get; set; }
//         public string regularMarketTime { get; set; }
//         public string gmtoffset { get; set; }
//         public string timezone { get; set; }
//         public string exchangeTimezoneName { get; set; }
//         public string regularMarketPrice { get; set; }
//         public string chartPreviousClose { get; set; }
//         public string previousClose { get; set; }
//         public string scale { get; set; }
//         public string priceHint { get; set; }
//         public Currenttradingperiod currentTradingPeriod { get; set; }
//         public Tradingperiod[][] tradingPeriods { get; set; }
//         public string dataGranularity { get; set; }
//         public string range { get; set; }
//         public string[] validRanges { get; set; }
//     }
//
//     public class Currenttradingperiod
//     {
//         public Pre pre { get; set; }
//         public Regular regular { get; set; }
//         public Post post { get; set; }
//     }
//
//     public class Pre
//     {
//         public string timezone { get; set; }
//         public string start { get; set; }
//         public string end { get; set; }
//         public string gmtoffset { get; set; }
//     }
//
//     public class Regular
//     {
//         public string timezone { get; set; }
//         public string start { get; set; }
//         public string end { get; set; }
//         public string gmtoffset { get; set; }
//     }
//
//     public class Post
//     {
//         public string timezone { get; set; }
//         public string start { get; set; }
//         public string end { get; set; }
//         public string gmtoffset { get; set; }
//     }
//
//     public class Tradingperiod
//     {
//         public string timezone { get; set; }
//         public string start { get; set; }
//         public string end { get; set; }
//         public string gmtoffset { get; set; }
//     }
//
//     public class Indicators
//     {
//         public Quote[] quote { get; set; }
//     }
//
//     public class Quote
//     {
//         public float?[] low { get; set; }
//         public float?[] close { get; set; }
//         public float?[] open { get; set; }
//         public float?[] high { get; set; }
//         public int?[] volume { get; set; }
//     }
// }