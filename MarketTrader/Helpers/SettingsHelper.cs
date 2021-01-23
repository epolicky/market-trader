using System;

namespace MarketTrader.WorkerService.Helpers
{
    public static class SettingsHelper
    {
        #region Robinhood Creds
        public static string RobinhoodClientID = MyAppData.Configuration.GetSection("RobinhoodClientID").Value;
        public static string RobinhoodDeviceToken = MyAppData.Configuration.GetSection("RobinhoodDeviceToken").Value;
        public static string RobinhoodUsername = MyAppData.Configuration.GetSection("RobinhoodUsername").Value;
        public static string RobinhoodPassword = MyAppData.Configuration.GetSection("RobinhoodPassword").Value;
        public static string RobinhoodAccountNumber = MyAppData.Configuration.GetSection("RobinhoodAccountNumber").Value;
        public static string RobinhoodURL = "https://api.robinhood.com";
        #endregion

        #region Algo 
        public static string TestDate = MyAppData.Configuration.GetSection("TestDate").Value;
        public static TimeSpan BuyEndTime = TimeSpan.Parse(MyAppData.Configuration.GetSection("BuyEndTime").Value);
        public static int QueueLimit = int.Parse(MyAppData.Configuration.GetSection("QueueLimit").Value);
        public static int GracePeriod = int.Parse(MyAppData.Configuration.GetSection("GracePeriod").Value);
        public static int MarketCapMin = int.Parse(MyAppData.Configuration.GetSection("MarketCapMin").Value);
        public static int OpenPositionsMin = int.Parse(MyAppData.Configuration.GetSection("OpenPositionsMin").Value);
        public static int AverageVolumeMin = int.Parse(MyAppData.Configuration.GetSection("AverageVolumeMin").Value);
        public static float PriceChangedPercentMin = float.Parse(MyAppData.Configuration.GetSection("PriceChangedPercentMin").Value);
        public static float CumPriceChangedPercentMin = float.Parse(MyAppData.Configuration.GetSection("CumPriceChangedPercentMin").Value);
        public static double VolumeChangedPercentMin = double.Parse(MyAppData.Configuration.GetSection("VolumeChangedPercentMin").Value);
        public static double volumeOverAvgMin = double.Parse(MyAppData.Configuration.GetSection("volumeOverAvgMin").Value);
        public static int MaxBet = int.Parse(MyAppData.Configuration.GetSection("MaxBet").Value);
        #endregion

        #region PostgreSQL
        public static string PostgreSQLConSting = MyAppData.Configuration.GetSection("PostgreSQLConSting").Value;
        #endregion
    }
}