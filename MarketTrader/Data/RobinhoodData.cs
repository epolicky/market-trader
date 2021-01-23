using MarketTrader.WorkerService.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers;
using MarketTrader.WorkerService.Helpers.Sandhills.Telematics.API.Helpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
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

        public List<Instrument> GetInstruments(string token)
        {
            var intruments = new List<Instrument>();
            string url = $"{SettingsHelper.RobinhoodURL}/instruments/";

            while (!string.IsNullOrWhiteSpace(url))
            {

                url = RetryHelper.Execute(() =>
                {
                    var request = (HttpWebRequest)WebRequest.Create(url);
                    request.Method = "GET";
                    request.Accept = "*/*";

                    using (var response = (HttpWebResponse)request.GetResponse())
                    using (var reader = new StreamReader(response.GetResponseStream()))
                    {
                        var result = (Instruments)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Instruments), new JsonSerializerSettings
                        {
                            NullValueHandling = NullValueHandling.Ignore
                        });


                        if (result?.results != null)
                            intruments.AddRange(result.results);

                        return result.next;
                    }
                }, 5000, 3);
            }

            return intruments;
        }

        public List<Stock> GetStocks(string token, string list)
        {
            try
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
            }
            catch (System.Exception)
            {
                LogHelper.WriteToFile(token + Environment.NewLine + list);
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
                    result.results = result.results.Where(x => x != null).ToArray();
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
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/marketdata/historicals/{symbol}/?bounds=regular&interval=5minute&span=day");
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

        public Order Order(string token, string symbol, string side, string price, string instrumentURL, int quantity)
        {
            var order = new Order();

            try
            {
                var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/orders/");
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded";
                request.Headers.Add("Authorization", "Bearer " + token);

                var content = HttpUtility.ParseQueryString(string.Empty);
                content["account"] = $"{SettingsHelper.RobinhoodURL}/accounts/{SettingsHelper.RobinhoodAccountNumber}/";
                content["instrument"] = instrumentURL;
                content["price"] = price;
                content["quantity"] = quantity.ToString();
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
                {
                    order = (Order)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Order), new StringEnumConverter());
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteToFile(ex.Message + Environment.NewLine + ex.StackTrace);
            }

            return order;
        }

        public Order GetOrder(string token, string id)
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/orders/{id}/");
                request.Method = "GET";
                request.Accept = "*/*";
                request.Headers.Add("Authorization", $"Bearer {token}");

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    return (DataModels.Robinhood.Order)JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(DataModels.Robinhood.Order), new StringEnumConverter());
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteToFile($"{ex.Message}{Environment.NewLine}{ex.StackTrace}");
                return new Order() { average_price = 1 };
            }
        }

        public List<DataModels.Robinhood.Quote> GetQuotes(string token, List<string> symbols)
        {
            var request = (HttpWebRequest)WebRequest.Create($"{SettingsHelper.RobinhoodURL}/quotes/?symbols={string.Join(",", symbols)}");
            request.Method = "GET";
            request.Accept = "*/*";
            request.Headers.Add("Authorization", "Bearer " + token);

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                string responsestring = reader.ReadToEnd();
                DataModels.Robinhood.Quotes result = (DataModels.Robinhood.Quotes)JsonConvert.DeserializeObject(responsestring, typeof(DataModels.Robinhood.Quotes), new StringEnumConverter());

                return result?.results?.ToList();
            }
        }
    }
}
