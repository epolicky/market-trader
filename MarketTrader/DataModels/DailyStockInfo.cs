using System;
using System.Collections.Generic;

namespace MarketTrader.WorkerService.DataModels
{
    public class DailyStockInfo
    {
        public FixedSizedQueue<double> PriceChangedPercentQueue { get; set; }
        public FixedSizedQueue<double> PriceChangedQueue { get; set; }
        public List<double> VolumeChangedPercentages { get; set; }
        public double PrevVolume { get; set; } = 0;
        public double PrevVolumeChangedPercent { get; set; } = 0;
        public double PrevPrice { get; set; } = 0;
        public double PreviousDayClose { get; set; } = 0;
        public double BuyPrice { get; set; } = 0;
        public double PeakPrice { get; set; } = 0;
        public DateTime BuyDate { get; set; } = DateTime.Now;
        public int GracePeriod { get; set; } = 0;

        public double Price { get; set; } = 0;
        public bool IsSold { get; set; } = false;
        public int BuyQuantity { get; set; } = 0;
        public DateTime LastUpdatedTime { get; set; } = DateTime.MinValue;
        public bool IsUpdated { get; set; } = false;
    }
}