using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web;

namespace MarketTrader.WorkerService.Data
{
    public class RobinhoodData
    {
        public List<string> GetListIDs(string token)
        {
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/midlands/lists/?owner_type=robinhood");
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("Authorization", "Bearer " + token);

            using (HttpWebResponse oResponse = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(oResponse.GetResponseStream()))
            {
                var result = (ListsResult)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(ListsResult), new StringEnumConverter());

                if (result?.results != null)
                    return result.results?.Select(x => x.id).ToList();
            }

            return new List<string>();
        }

        public List<Stock> GetStocks(string token, string list)
        {
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/midlands/lists/items/?list_id={list}");
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("Authorization", "Bearer " + token);

            using (HttpWebResponse oResponse = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(oResponse.GetResponseStream()))
            {
                var result = (StockResult)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(StockResult), new StringEnumConverter());

                if (result?.results != null)
                    return result.results.ToList();
            }

            return new List<Stock>();
        }

        public List<StockDetail> GetStockDetails(string token, List<string> symbols)
        {
            string stockstring = string.Join(",", symbols);
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/fundamentals/?symbols={stockstring}");
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("Authorization", "Bearer " + token);

            using (HttpWebResponse oResponse = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(oResponse.GetResponseStream()))
            {
                var result = (StockDetails)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(StockDetails), new StringEnumConverter());

                if (result != null)
                {
                    for (int i = 0; i < result.results.Count(); i++)
                    {
                        result.results[i].symbol = symbols[i];
                    }
                }
                return result?.results?.ToList();
            }
        }

        public Token GetToken()
        {
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/oauth2/token/");
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";

            var content = HttpUtility.ParseQueryString(string.Empty);
            content["client_id"] = SettingsHelper.RobinhoodClientID;
            content["device_token"] = SettingsHelper.RobinhoodDeviceToken;
            content["expires_in"] = "86400";
            content["grant_type"] = "password";
            content["scope"] = "internal";
            content["username"] = SettingsHelper.RobinhoodUsername;
            content["password"] = SettingsHelper.RobinhoodPassword;

            byte[] data = Encoding.ASCII.GetBytes(content.ToString());
            request.ContentLength = data.Length;
            using (var stream = request.GetRequestStream())
                stream.Write(data, 0, data.Length);

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return (Token)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Token), new StringEnumConverter());
        }

        public List<Historical> GetHistoricalQuote(string token, string symbol)
        {
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/marketdata/historicals/{symbol}/?bounds=regular&interval=5minute&span=week");
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("Authorization", "Bearer " + token);

            using (HttpWebResponse oResponse = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(oResponse.GetResponseStream()))
            {
                var result = (DataModels.Robinhood.HistoricalQuote)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.Robinhood.HistoricalQuote), new StringEnumConverter());

                if (result?.historicals != null)
                    return result.historicals.ToList();
            }

            return new List<Historical>();
        }

        public Token Order(string token, string symbol, string side, string price, string instrumentURL)
        {
            string test = SettingsHelper.RobinhoodURL;
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/orders/");
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Headers.Add("Authorization", "Bearer " + token);

            var content = HttpUtility.ParseQueryString(string.Empty);
            content["account"] = $"{SettingsHelper.RobinhoodURL}/accounts/{SettingsHelper.RobinhoodAccountNumber}/";
            content["instrument"] = instrumentURL;
            content["price"] = price;
            content["quantity"] = "1";
            content["side"] = side;
            content["symbol"] = symbol;
            content["time_in_force"] = "gfd";
            content["trigger"] = "immediate";
            content["type"] = "market";

            byte[] data = Encoding.ASCII.GetBytes(content.ToString());
            request.ContentLength = data.Length;
            using (var stream = request.GetRequestStream())
                stream.Write(data, 0, data.Length);

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return (Token)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Token), new StringEnumConverter());
        }
    }
}
