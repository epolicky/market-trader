using System;

namespace MarketTrader.WorkerService.DataModels
{
    public class DailyStockInfo
    {
        public FixedSizedQueue<double> PriceChangedQueue { get; set; }
        public FixedSizedQueue<double> VolumeQueue { get; set; }
        public double PrevPrice { get; set; } = 0;
        public double PreviousDayClose { get; set; } = 0;
        public double BuyPrice { get; set; } = 0;
        public double PeakPrice { get; set; } = 0;
        public DateTime BuyDate { get; set; } = DateTime.Now;
        public int GracePeriod { get; set; } = 0;
        public double BuyVolumeChanged { get; set; } = 0;
        public double BuyVolumeAvgSum { get; set; } = 0;

        public double Price { get; set; } = 0;
        public bool IsSold { get; set; } = false;
    }
}