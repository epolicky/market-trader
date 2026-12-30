using MarketTrader.WorkerService.Data;
using MarketTrader.WorkerService.Managers;
using Moq;
using NUnit.Framework;

namespace MarketTrader.Tests
{
    public class Tests
    {
        private readonly Mock<RobinhoodDataManager> _robinhoodDataManager;
        //private readonly Mock<RobinhoodData> _robinhoodData;
        //private readonly Mock<IMemoryCache> _cacheHelper;
        //private readonly Mock<IMapper> _mapper;

        public Tests()
        {
            var cacheHelper = new Mock<IMemoryCache>();
            var mapper = new Mock<IMapper>();
            var robinhoodData = new Mock<RobinhoodData>();
            _robinhoodDataManager = new Mock<RobinhoodDataManager>(robinhoodData.Object, cacheHelper.Object, mapper.Object);
        }

        [SetUp]
        public void Setup()
        {
        }


        //[Test]
        //public void Test1()
        //{
        //    //Token token = robinhoodData.< Token > (x => x.GetToken());

        //    //Assert.IsTrue(string.IsNullOrWhiteSpace(token?.access_token) == false);
        //}

        [Test]
        public void Test2()
        {
            var token = RobinhoodData.GetToken();

            Assert.IsTrue(!string.IsNullOrWhiteSpace(token?.AccessToken));

            var instruments = _robinhoodDataManager.Object.GetAllInstruments();

            Assert.IsTrue(instruments.Count > 0);
        }
    }
}