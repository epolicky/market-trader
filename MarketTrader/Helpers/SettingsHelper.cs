using System;
using System.Collections.Generic;
using System.Text;

namespace MarketTrader.WorkerService.Helpers
{
    public static class SettingsHelper
    {
        #region Robinhood Creds
        public static string RobinhoodClientID => MyAppData.Configuration.GetSection("RobinhoodClientID").Value;
        public static string RobinhoodDeviceToken => MyAppData.Configuration.GetSection("RobinhoodDeviceToken").Value;
        public static string RobinhoodUsername => MyAppData.Configuration.GetSection("RobinhoodUsername").Value;
        public static string RobinhoodPassword => MyAppData.Configuration.GetSection("RobinhoodPassword").Value;
        #endregion

        public static string RobinhoodTokenURL = "https://api.robinhood.com/oauth2/token/";
        public static string RobinhoodStockURL = "https://api.robinhood.com/midlands/lists/items/?list_id=e8ef4c1f-244f-4db5-a582-c4c37f3c8e8e";
    }
}