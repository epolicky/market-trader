using System;

namespace MarketTrader.WorkerService.DataModels
{
    public class DailyStockInfo
    {
        public FixedSizedQueue<float> PriceChangedQueue { get; set; }
        public FixedSizedQueue<float> VolumeChangedQueue { get; set; }
        public float PrevPrice { get; set; } = 0;
        public float BuyPrice { get; set; } = 0;
        public float PeakPrice { get; set; } = 0;
        public DateTime BuyDate { get; set; } = DateTime.Now;
        public int GracePeriod { get; set; } = 0;
        public double BuyVolumeChanged { get; set; } = 0;
        public double BuyVolumeAvgSum { get; set; } = 0;

        public float Price { get; set; } = 0;
        public bool IsSold { get; set; } = false;
    }
}