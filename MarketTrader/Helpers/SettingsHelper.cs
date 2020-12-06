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
        public static TimeSpan StartTime = TimeSpan.Parse(MyAppData.Configuration.GetSection("StartTime").Value);
        public static TimeSpan EndTime = TimeSpan.Parse(MyAppData.Configuration.GetSection("EndTime").Value);
        public static int PriceChangedQueueLimit = int.Parse(MyAppData.Configuration.GetSection("PriceChangedQueueLimit").Value);
        public static int GracePeriod = int.Parse(MyAppData.Configuration.GetSection("GracePeriod").Value);
        public static float PriceChangedThreshold = float.Parse(MyAppData.Configuration.GetSection("PriceChangedThreshold").Value);
        public static int MarketCapMin = int.Parse(MyAppData.Configuration.GetSection("MarketCapMin").Value);
        public static int OpenPositionsMin = int.Parse(MyAppData.Configuration.GetSection("OpenPositionsMin").Value);
        public static int AverageVolumeMin = int.Parse(MyAppData.Configuration.GetSection("AverageVolumeMin").Value);
        public static int PricePercentChangedMin = int.Parse(MyAppData.Configuration.GetSection("PricePercentChangedMin").Value);
        public static double volumeOverAvgMin = double.Parse(MyAppData.Configuration.GetSection("volumeOverAvgMin").Value);
        #endregion
    }
}