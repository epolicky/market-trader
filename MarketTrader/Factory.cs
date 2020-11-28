using MarketTrader.WorkerService.Data;
using Microsoft.Extensions.Caching.Memory;

namespace MarketTrader.WorkerService
{
    public class Factory
    {
        private readonly IMemoryCache cacheHelper;
        public Factory(IMemoryCache cacheHelper)
        {
            this.cacheHelper = cacheHelper;
        }

        #region
        private RobinhoodData _oRobinhoodData;
        public RobinhoodData oRobinhoodData
        {
            get
            {
                if (_oRobinhoodData == null)
                    _oRobinhoodData = new RobinhoodData();

                return _oRobinhoodData;
            }
        }
        #endregion
    }
}
