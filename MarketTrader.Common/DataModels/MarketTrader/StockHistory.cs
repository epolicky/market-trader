// using Npgsql;
// using System;
//
// namespace MarketTrader.Common.DataModels.MarketTrader
// {
//     public class StockHistory
//     {
//        private int? StockHistoryId { get; set; }
//        private string Symbol { get; set; }
//        private float? Open { get; set; }
//        private float? Low { get; set; }
//        private float? High { get; set; }
//        private int? Volume { get; set; }
//        private double? AverageVolume { get; set; }
//        private float? High52Weeks { get; set; }
//        private float? Low52Weeks { get; set; }
//        private long? MarketCap { get; set; }
//        private float? AskPrice { get; set; }
//        private int? AskSize { get; set; }
//        private float? BidPrice { get; set; }
//        private int? BidSize { get; set; }
//        private float? LastTradePrice { get; set; }
//        private float? PreviousClose { get; set; }
//        private DateTime? UpdatedAt { get; set; }
//
//         public StockHistory(NpgsqlDataReader data)
//         {
//             StockHistoryId = int.TryParse(data["stockhistory_id"]?.ToString(), out var stockhistoryId) ? stockhistoryId : (int?) null;
//             Symbol = data["symbol"]?.ToString();
//             Open = float.TryParse(data["open"]?.ToString(), out var open) ? open : (float?) null;
//             Low = float.TryParse(data["low"]?.ToString(), out var low) ? low : (float?) null;
//             High = float.TryParse(data["high"]?.ToString(), out var high) ? high : (float?) null;
//             Volume = int.TryParse(data["volume"]?.ToString(), out var volume) ? volume : (int?) null;
//             AverageVolume = double.TryParse(data["average_volume"]?.ToString(), out var averageVolume) ? averageVolume : (double?) null;
//             High52Weeks = float.TryParse(data["high_52_weeks"]?.ToString(), out var high52Weeks) ? high52Weeks : (float?) null;
//             Low52Weeks = float.TryParse(data["low_52_weeks"]?.ToString(), out var low52Weeks) ? low52Weeks : (float?) null;
//             MarketCap = long.TryParse(data["market_cap"]?.ToString(), out var marketCap) ? marketCap : (long?) null;
//             AskPrice = float.TryParse(data["ask_price"]?.ToString(), out var askPrice) ? askPrice : (float?) null;
//             AskSize = int.TryParse(data["ask_size"]?.ToString(), out var askSize) ? askSize : (int?) null;
//             BidPrice = float.TryParse(data["bid_price"]?.ToString(), out var bidPrice) ? bidPrice : (float?) null;
//             BidSize = int.TryParse(data["bid_size"]?.ToString(), out var bidSize) ? bidSize : (int?) null;
//             LastTradePrice = float.TryParse(data["last_trade_price"]?.ToString(), out var lastTradePrice) ? lastTradePrice : (float?) null;
//             PreviousClose = float.TryParse(data["previous_close"]?.ToString(), out var previousClose) ? previousClose : (float?) null;
//             UpdatedAt = DateTime.TryParse(data["updated_at"]?.ToString(), out var updatedAt) ? updatedAt : (DateTime?) null;
//         }
//     }
// }