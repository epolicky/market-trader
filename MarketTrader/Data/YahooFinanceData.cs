// using Newtonsoft.Json;
// using Newtonsoft.Json.Converters;
// using System.Collections.Generic;
// using System.IO;
// using System.Linq;
// using System.Net;
//
// namespace MarketTrader.WorkerService.Data
// {
//     public class YahooFinanceData
//     {
//         public List<DataModels.YahooFinance.Price> GetSameWeekHistory(string symbol)
//         {
//             string url = $"https://apidojo-yahoo-finance-v1.p.rapidapi.com/stock/v3/get-historical-data?symbol={symbol}&region=US";
//             var request = (HttpWebRequest)WebRequest.Create(url);
//             request.Method = "GET";
//             request.Accept = "*/*";
//             request.Headers.Add("x-rapidapi-key", "YOUR_RAPIDAPI_KEY");
//             request.Headers.Add("x-rapidapi-host", "apidojo-yahoo-finance-v1.p.rapidapi.com");
//             request.Headers.Add("useQueryString", "true");
//
//             using (var response = (HttpWebResponse)request.GetResponse())
//             using (var reader = new StreamReader(response.GetResponseStream()))
//             {
//                 DataModels.YahooFinance.HistoricalData result = (DataModels.YahooFinance.HistoricalData)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.YahooFinance.HistoricalData), new StringEnumConverter());
//                 return result?.prices;
//                 var price = result.prices.FirstOrDefault(x => x.date == "1607092200");
//
//                 //if (price != null)
//                 //{
//                 //    if ((price.close / price.open) - 1 > .1)
//                 //        LogHelper.WriteToFile($"Greater than 10% - {symbol} - {(price.close / price.open) - 1}");
//                 //}
//                 //else
//                 //{
//                 //    LogHelper.WriteToFile($"price doesn't exist at date.");
//                 //}
//             }
//         }
//
//         //This is shitty data...  That was a giant waste of time.
//         //public DataModels.YahooFinance.Result GetV8QueryData(string symbol)
//         //{
//         //    string url = $"https://query1.finance.yahoo.com/v8/finance/chart/{symbol}?interval=1m&period1={DateTimeOffset.Parse(SettingsHelper.TestDate + " 00:00:00").ToUnixTimeSeconds()}&period2={DateTimeOffset.Parse(SettingsHelper.TestDate + " 23:59:59").ToUnixTimeSeconds()}";
//         //    var request = (HttpWebRequest)WebRequest.Create(url);
//         //    request.Method = "GET";
//         //    request.Accept = "*/*";
//
//         //    using (var response = (HttpWebResponse)request.GetResponse())
//         //    using (var reader = new StreamReader(response.GetResponseStream()))
//         //    {
//         //        DataModels.YahooFinance.V8QueryData queryData = (DataModels.YahooFinance.V8QueryData)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.YahooFinance.V8QueryData), new StringEnumConverter());
//
//         //        return queryData?.chart?.result?.FirstOrDefault();
//         //    }
//         //}
//
//         public List<DataModels.YahooFinance.QuoteResult> GetQuotes(List<string> symbols)
//         {
//             string url = $"https://apidojo-yahoo-finance-v1.p.rapidapi.com/market/v2/get-quotes?region=US&symbols={string.Join(",", symbols)}";
//             var request = (HttpWebRequest)WebRequest.Create(url);
//             request.Method = "GET";
//             request.Accept = "*/*";
//             request.Headers.Add("x-rapidapi-key", "YOUR_RAPIDAPI_KEY");
//             request.Headers.Add("x-rapidapi-host", "apidojo-yahoo-finance-v1.p.rapidapi.com");
//             request.Headers.Add("useQueryString", "true");
//
//             using (var response = (HttpWebResponse)request.GetResponse())
//             using (var reader = new StreamReader(response.GetResponseStream()))
//             {
//                 DataModels.YahooFinance.QuoteData result = (DataModels.YahooFinance.QuoteData)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.YahooFinance.QuoteData), new StringEnumConverter());
//
//                 if (result?.quoteResponse?.result == null || result.quoteResponse.result.Count() == 0)
//                 {
//                     var test = "x";
//                 }
//
//                 return result?.quoteResponse?.result?.ToList();
//             }
//         }
//     }
// }