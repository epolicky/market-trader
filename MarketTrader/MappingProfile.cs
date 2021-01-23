using AutoMapper;
using MarketTrader.WorkerService.DataModels.Robinhood;

namespace MarketTrader.WorkerService
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Add as many of these lines as you need to map your objects
            CreateMap<StockDetail, StockHistory>();
            CreateMap<Quote, StockHistory>();
        }
    }
}
