using MarketTrader.WorkerService.Helpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.IO;
using System.Linq;
using System.Net;

namespace MarketTrader.WorkerService.Data
{
    public class YahooFinanceData
    {
        public void GetSameWeekHistory(string symbol)
        {
            string url = $"https://apidojo-yahoo-finance-v1.p.rapidapi.com/stock/v3/get-historical-data?symbol={symbol}&region=US";
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("x-rapidapi-key", "REMOVED");
            request.Headers.Add("x-rapidapi-host", "apidojo-yahoo-finance-v1.p.rapidapi.com");
            request.Headers.Add("useQueryString", "true");

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                string responsestring = reader.ReadToEnd();
                DataModels.YahooFinance.HistoricalData result = (DataModels.YahooFinance.HistoricalData)JsonConvert.DeserializeObject(responsestring, typeof(DataModels.YahooFinance.HistoricalData), new StringEnumConverter());

                var price = result.prices.FirstOrDefault(x => x.date == "1605882600");

                if (price != null)
                {
                    if ((price.close / price.open) - 1 > .1)
                        LogHelper.WriteToFile($"Greater than 10% - {symbol} - {(price.close / price.open) - 1}");
                }
                else
                {
                    LogHelper.WriteToFile($"price doesn't exist at date.");
                }
            }
        }

        public DataModels.YahooFinance.Result GetV8QueryData(string symbol)
        {
            string url = $"https://query1.finance.yahoo.com/v8/finance/chart/{symbol}?interval=1m&period1={DateTimeOffset.Parse(SettingsHelper.TestDate + " 00:00:00").ToUnixTimeSeconds()}&period2={DateTimeOffset.Parse(SettingsHelper.TestDate + " 23:59:59").ToUnixTimeSeconds()}";
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "*/*";

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                DataModels.YahooFinance.V8QueryData queryData = (DataModels.YahooFinance.V8QueryData)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.YahooFinance.V8QueryData), new StringEnumConverter());

                return queryData?.chart?.result?.FirstOrDefault();
            }
        }
    }
}