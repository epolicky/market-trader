using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketTrader.Common.Configurations
{
    public class MarketTraderConfiguration
    {
        public const string SectionName = "MarketTrader";

        public TimeSpan BuyStartTime { get; set; }
        public TimeSpan BuyEndTime { get; set; }
        public int QueueLimit { get; set; }
        public int GracePeriod { get; set; }
        public int MaxBet { get; set; }
    }
}
