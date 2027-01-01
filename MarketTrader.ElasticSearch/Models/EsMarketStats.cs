using Nest;

namespace MarketTrader.ElasticSearch.Models
{

    [ElasticsearchType(RelationName = "marketstats")]
    public class EsMarketStats
    {
        [Text(Name = "asksize")]
        public int? AskSize { get; set; }
        [Text(Name = "average_volume")]
        public int? AverageVolume { get; set; }
        [Text(Name = "avgpricevel")]
        public double? AvgPriceVel { get; set; }
        [Text(Name = "avgvolvel")]
        public double? AvgVolVel { get; set; }
        [Text(Name = "bidprice")]
        public float? BidPrice { get; set; }
        [Text(Name = "bidsize")]
        public int? BidSize { get; set; }
        [Text(Name = "cumpriceacceleration")]
        public double? CumPriceAcceleration { get; set; }
        //[Text(Name = "cumpricechangeoveravg")]
        //public double? CumPriceChangeOverAvg { get; set; }
        [Text(Name = "cumpricevel")]
        public double? CumPriceVel { get; set; }
        [Text(Name = "cumvolacc")]
        public double? CumVolAcc { get; set; }
        [Text(Name = "cumvolaccavg")]
        public double? CumVolAccAvg { get; set; }
        //[Text(Name = "cumvolumechangeoveravg")]
        //public double? CumVolumeChangeOverAvg { get; set; }
        [Text(Name = "cumvolvel")]
        public long? CumVolVel { get; set; }
        [Text(Name = "eightemadiff")]
        public double? EightEmaDiff { get; set; }
        [Text(Name = "eightematwentyemadiff")]
        public double? EightEmaTwentyEmaDiff { get; set; }
        [Text(Name = "finalgains")]
        public double? FinalGains { get; set; }
        [Text(Name = "market_cap")]
        public long? MarketCap { get; set; }
        [Text(Name = "novolchangecount")]
        public long? NoVolChangeCount { get; set; }
        [Text(Name = "priceacceleration")]
        public double? PriceAcceleration { get; set; }
        //[Text(Name = "pricechangeoveravg")]
        //public double? PriceChangeOverAvg { get; set; }
        [Text(Name = "pricepercentincreaseatopen")]
        public double? PricePercentIncreaseAtOpen { get; set; }
        [Text(Name = "pricevel")]
        public double? PriceVel { get; set; }
        [Text(Name = "rsi")]
        public double? Rsi { get; set; }
        [Text(Name = "s")]
        public int? S { get; set; }
        [Text(Name = "symbol")]
        public string Symbol { get; set; }
        [Text(Name = "twentyemadiff")]
        public double? TwentyEmaDiff { get; set; }
        [Text(Name = "updated_at_date")]
        public DateTime? UpdatedAtDate { get; set; }
        [Text(Name = "updated_at_time")]
        public DateTime? UpdatedAtTime { get; set; }
        [Text(Name = "vol")]
        public int? Vol { get; set; }
        [Text(Name = "volacc")]
        public double? VolAcc { get; set; }
        [Text(Name = "volchange")]
        public int? VolChange { get; set; }
        //[Text(Name = "volumechangeoveravg")]
        //public double? VolumeChangeOverAvg { get; set; }
        [Text(Name = "volvel")]
        public int? VolVel { get; set; }
        [Text(Name = "vwapdiff")]
        public double? VwapDiff { get; set; }
    }
}
