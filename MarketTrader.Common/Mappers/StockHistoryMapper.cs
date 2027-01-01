using MarketTrader.Common.DataModels.Robinhood;

namespace MarketTrader.Common.Mappers
{
    public static class StockHistoryMapper
    {
        /// <summary>
        /// Combines a stock's details and quote into the row saved to the database.
        /// The symbol comes from the quote, since details are only matched to symbols by position.
        /// </summary>
        public static StockHistory ToStockHistory(StockDetail details, Quote quote) => new()
        {
            Symbol = quote.Symbol,
            Open = details.Open,
            High = details.High,
            Low = details.Low,
            Volume = (float)details.Volume,
            AverageVolume = details.AverageVolume,
            High52Weeks = details.High52Weeks,
            Low52Weeks = details.Low52Weeks,
            MarketCap = details.MarketCap,
            AskPrice = quote.AskPrice,
            AskSize = quote.AskSize,
            BidPrice = quote.BidPrice,
            BidSize = quote.BidSize,
            LastTradePrice = quote.LastTradePrice,
            LastExtendedHoursTradePrice = quote.LastExtendedHoursTradePrice,
            PreviousClose = quote.PreviousClose,
            UpdatedAt = quote.UpdatedAt
        };
    }
}
