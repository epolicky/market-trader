using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace MarketTrader.WorkerService.DataModels
{
    public class DailyStockInfo
    {
        public FixedSizedQueue<double> PriceChangedPercentQueue { get; set; }
        public FixedSizedQueue<double> PriceChangedQueue { get; set; }
        public FixedSizedQueue<float> VolumeChangedQueue { get; set; }
        public ConcurrentQueue<float> PvQueue { get; set; }
        public List<double> VolumeChangedPercentages { get; set; }
        public float PrevVolume { get; set; }
        //public double PrevVolumeChangedPercent { get; set; } = 0;
        public float PrevPrice { get; set; }
        public float? PrevCumVolumeChangedOverAvg { get; set; }
        public double PrevPriceChangedOverAvg { get; set; }
        public double PrevCumPriceChangedOverAvg { get; set; }

        //public double PreviousDayClose { get; set; } = 0;
        public double BuyPrice { get; set; } = 0;
        //public double PeakPrice { get; set; } = 0;
        public DateTime BuyDate { get; set; } = DateTime.Now;
        public int GracePeriod { get; set; }

        //public double Price { get; set; } = 0;
        //public bool IsSold { get; set; } = false;
        public int BuyQuantity { get; set; }
        public DateTime LastUpdatedTime { get; set; } = DateTime.MinValue;
        public bool IsUpdated { get; set; }
    }
}