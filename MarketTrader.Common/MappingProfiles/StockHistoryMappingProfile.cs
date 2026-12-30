using AutoMapper;
using MarketTrader.Common.DataModels.Robinhood;

namespace MarketTrader.Common.MappingProfiles
{
    public class StockHistoryMappingProfile : Profile
    {
        public StockHistoryMappingProfile()
        {
            // Add as many of these lines as you need to map your objects
            CreateMap<StockDetail, StockHistory>();
            CreateMap<Quote, StockHistory>();
        }
    }
}
