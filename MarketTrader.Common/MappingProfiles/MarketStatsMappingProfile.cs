using AutoMapper;
using MarketTrader.Common.DataModels.MarketTrader;
using MarketTrader.Common.Models;

namespace MarketTrader.Common.MappingProfiles
{
    public class MarketStatsMappingProfile : Profile
    {
        public MarketStatsMappingProfile()
        {
            CreateMap<MarketStats, EsMarketStats>()
                .ForMember(x => x.UpdatedAtDate, x => x.MapFrom(y => y.UpdatedAt))
                .ForMember(x => x.UpdatedAtTime, x => x.MapFrom(y => y.UpdatedAt));
        }
    }
}