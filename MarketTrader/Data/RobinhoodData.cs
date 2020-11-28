using MarketTrader.WorkerService.DataModels;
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
        public List<Results> GetStocks(string token)
        {
            var request = (HttpWebRequest)WebRequest.Create(SettingsHelper.RobinhoodStockURL);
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

            return new List<Results>();
        }

        public Token GetToken()
        {
            var request = (HttpWebRequest)WebRequest.Create(SettingsHelper.RobinhoodTokenURL);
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
    }
}
