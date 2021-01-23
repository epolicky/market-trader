using AutoMapper;
using MarketTrader.WorkerService.Data;
using MarketTrader.WorkerService.Managers;
using Microsoft.Extensions.Caching.Memory;

namespace MarketTrader.WorkerService
{
    public class Factory
    {
        private readonly IMapper mapper;
        private readonly IMemoryCache cacheHelper;
        public Factory(IMemoryCache cacheHelper, IMapper mapper)
        {
            this.cacheHelper = cacheHelper;
            this.mapper = mapper;
        }

        #region Data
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

        private YahooFinanceData _oYahooFinanceData;
        public YahooFinanceData oYahooFinanceData
        {
            get
            {
                if (_oYahooFinanceData == null)
                    _oYahooFinanceData = new YahooFinanceData();

                return _oYahooFinanceData;
            }
        }
        #endregion

        #region Managers
        private RobinhoodDataManager _oRobinhoodDataManager;
        public RobinhoodDataManager oRobinhoodDataManager
        {
            get
            {
                if (_oRobinhoodDataManager == null)
                    _oRobinhoodDataManager = new RobinhoodDataManager(this, cacheHelper, mapper);

                return _oRobinhoodDataManager;
            }
        }

        private YahooFinanceDataManager _oYahooFinanceDataManager;
        public YahooFinanceDataManager oYahooFinanceDataManager
        {
            get
            {
                if (_oYahooFinanceDataManager == null)
                    _oYahooFinanceDataManager = new YahooFinanceDataManager(this);

                return _oYahooFinanceDataManager;
            }
        }

        private WorkerManager _oWorkerManager;
        public WorkerManager oWorkerManager
        {
            get
            {
                if (_oWorkerManager == null)
                    _oWorkerManager = new WorkerManager(this, cacheHelper);

                return _oWorkerManager;
            }
        }
        #endregion
    }
}
