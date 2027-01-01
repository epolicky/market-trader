using MarketTrader.Common.Configurations;
using MarketTrader.Common.DataModels.Robinhood;
using MarketTrader.WorkerService.Helpers.MarketTrader.WorkerService.Helpers;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace MarketTrader.WorkerService.Services;

public class RobinhoodService(IHttpClientFactory httpClientFactory,
IOptions<RobinhoodConfiguration> robinhoodConfiguration,
TimeProvider timeProvider)
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly RobinhoodConfiguration _robinhoodConfiguration = robinhoodConfiguration.Value;

    // public List<string> GetListIDs(string token)
    // {
    //     var request = (HttpWebRequest) WebRequest.Create($"{SettingsHelper.RobinhoodUrl}/midlands/lists/?owner_type=robinhood");
    //     request.Method = "GET";
    //     request.Accept = "*/*";
    //     request.Headers.Add("Authorization", "Bearer " + token);
    //
    //     using var response = request.GetResponse();
    //     var stream = response.GetResponseStream();
    //
    //     if (stream == null)
    //         throw new Exception("GetListIDs() error - No response returned.");
    //
    //     using var reader = new StreamReader(stream);
    //     var result = (ListsResult) JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(ListsResult), new StringEnumConverter());
    //
    //     if (result?.results != null)
    //         return result.results?.Select(x => x.id).ToList();
    //
    //     return new List<string>();
    // }

    // public Instrument GetInstrument(string token, string symbol)
    // {
    //     var url = $"{SettingsHelper.RobinhoodUrl}/instruments/?symbol={symbol}";
    //
    //     return RetryHelper.Execute(() =>
    //     {
    //         var request = (HttpWebRequest) WebRequest.Create(url);
    //         request.Method = "GET";
    //         request.Accept = "*/*";
    //
    //         using var response = (HttpWebResponse) request.GetResponse();
    //         var stream = response.GetResponseStream();
    //
    //         if (stream == null)
    //             throw new Exception("GetInstrument() error - No response returned.");
    //
    //         using var reader = new StreamReader(stream);
    //         var result = (Instruments) JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Instruments), new JsonSerializerSettings
    //         {
    //             NullValueHandling = NullValueHandling.Ignore
    //         });
    //
    //         return result?.results?.FirstOrDefault();
    //     }, 5000);
    // }

    public async Task<IEnumerable<Instrument>> GetInstrumentsAsync(CancellationToken cancellationToken)
    {
        var instruments = new List<Instrument>();
        var url = $"{_robinhoodConfiguration.BaseUrl}/instruments/";
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        using var httpClient = _httpClientFactory.CreateClient();

        while (!string.IsNullOrWhiteSpace(url))
        {
            var currentUrl = url;
            url = await RetryHelper.ExecuteAsync(async () =>
            {
                var response = await httpClient.GetAsync(currentUrl, cancellationToken);
                response.EnsureSuccessStatusCode();

                var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = JsonSerializer.Deserialize<Instruments>(responseText, jsonOptions);

                if (result?.Results != null)
                    instruments.AddRange(result.Results);

                return result?.Next;
            }, 5000, cancellationToken, timeProvider: timeProvider);
        }

        return instruments;
    }

    // public List<Stock> GetStocks(string token, string list)
    // {
    //     try
    //     {
    //         var request = (HttpWebRequest) WebRequest.Create($"{SettingsHelper.RobinhoodUrl}/midlands/lists/items/?list_id={list}");
    //         request.Method = "GET";
    //         request.Accept = "*/*";
    //         request.Headers.Add("Authorization", "Bearer " + token);
    //
    //         using var response = (HttpWebResponse) request.GetResponse();
    //         var stream = response.GetResponseStream();
    //
    //         if (stream == null)
    //             throw new Exception("GetStocks() error - No response returned.");
    //
    //         using var reader = new StreamReader(stream);
    //         var result = (StockResult) JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(StockResult), new StringEnumConverter());
    //
    //         if (result?.results != null)
    //             return result.results.ToList();
    //     }
    //     catch (Exception)
    //     {
    //         LogHelper.WriteToFile(token + Environment.NewLine + list);
    //     }
    //
    //     return new List<Stock>();
    // }

    public async Task<IEnumerable<StockDetail>> GetStockDetailsAsync(string token,
        List<string> symbols,
        CancellationToken cancellationToken)
    {
        var symbolsString = string.Join(",", symbols);

        using var httpClient = _httpClientFactory.CreateClient();
        //httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);

        var response = await httpClient.GetAsync($"{_robinhoodConfiguration.BaseUrl}/fundamentals/?symbols={symbolsString}", cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
        var result = JsonSerializer.Deserialize<StockDetails>(responseText, jsonOptions);

        if (result == null)
            return null;

        result.Results = [.. result.Results.Where(x => x != null)];

        for (var i = 0; i < result.Results.Length; i++)
            result.Results[i].Symbol = symbols[i];

        return result.Results?.ToList();
    }

    //public static string GenerateDeviceToken()
    //{
    //    List<int> rands = [];
    //    var rng = new Random();
    //    for (int i = 0; i < 16; i++)
    //    {
    //        var r = rng.NextDouble();
    //        double rand = 4294967296.0 * r;
    //        rands.Add(((int)((uint)rand >> ((3 & i) << 3))) & 255);
    //    }

    //    List<string> hex = [];
    //    for (int i = 0; i < 256; ++i)
    //    {
    //        hex.Add(Convert.ToString(i + 256, 16).Substring(1));
    //    }

    //    string id = "";
    //    for (int i = 0; i < 16; i++)
    //    {
    //        id += hex[rands[i]];

    //        if (i == 3 || i == 5 || i == 7 || i == 9)
    //        {
    //            id += "-";
    //        }
    //    }

    //    return id;
    //}

    //public async Task<Token> GetTokenAsync()
    //{
    //    var test1 = GenerateDeviceToken();

    //    using var httpClient = _httpClientFactory.CreateClient();

    //    var content = new FormUrlEncodedContent(new Dictionary<string, string>
    //    {
    //        ["client_id"] = _robinhoodConfiguration.ClientID,
    //        ["device_token"] = _robinhoodConfiguration.DeviceToken,
    //        ["expires_in"] = "86400",
    //        ["grant_type"] = "password",
    //        ["scope"] = "internal",
    //        ["username"] = _robinhoodConfiguration.Username,
    //        ["password"] = _robinhoodConfiguration.Password
    //    });

    //    var response = await httpClient.PostAsync($"{_robinhoodConfiguration.BaseUrl}/oauth2/token/", content);
    //    response.EnsureSuccessStatusCode();

    //    var responseText = await response.Content.ReadAsStringAsync();
    //    return JsonSerializer.Deserialize<Token>(responseText, new JsonSerializerOptions
    //    {
    //        PropertyNameCaseInsensitive = true
    //    });
    //}

    // public IEnumerable<Historical> GetHistoricalQuote(string token, string symbol)
    // {
    //     var request = (HttpWebRequest) WebRequest.Create(
    //         $"{SettingsHelper.RobinhoodUrl}/marketdata/historicals/{symbol}/?bounds=regular&interval=5minute&span=day");
    //     request.Method = "GET";
    //     request.Accept = "*/*";
    //     request.Headers.Add("Authorization", "Bearer " + token);
    //
    //     using var response = (HttpWebResponse) request.GetResponse();
    //     var stream = response.GetResponseStream();
    //
    //     if (stream == null)
    //         throw new Exception("GetHistoricalQuote() error - No response returned.");
    //
    //     using var reader = new StreamReader(stream);
    //     var result = (HistoricalQuote) JsonConvert.DeserializeObject(reader.ReadToEnd(),
    //         typeof(HistoricalQuote), new StringEnumConverter());
    //
    //     return result?.historicals ?? Enumerable.Empty<Historical>();
    // }

    // public Order Order(string token, string symbol, string side, string price, string instrumentUrl, int quantity)
    // {
    //     var order = new Order();
    //
    //     try
    //     {
    //         var request = (HttpWebRequest) WebRequest.Create($"{SettingsHelper.RobinhoodUrl}/orders/");
    //         request.Method = "POST";
    //         request.ContentType = "application/x-www-form-urlencoded";
    //         request.Headers.Add("Authorization", "Bearer " + token);
    //
    //         var content = HttpUtility.ParseQueryString(string.Empty);
    //         content["account"] = $"{SettingsHelper.RobinhoodUrl}/accounts/{SettingsHelper.RobinhoodAccountNumber}/";
    //         content["instrument"] = instrumentUrl;
    //         content["price"] = price;
    //         content["quantity"] = quantity.ToString();
    //         content["side"] = side;
    //         content["symbol"] = symbol;
    //         content["time_in_force"] = "gfd";
    //         content["trigger"] = "immediate";
    //         content["type"] = "market";
    //
    //         var data = Encoding.ASCII.GetBytes(content.ToString());
    //         request.ContentLength = data.Length;
    //
    //         using var requestStream = request.GetRequestStream();
    //         requestStream.Write(data, 0, data.Length);
    //
    //         using var response = (HttpWebResponse) request.GetResponse();
    //         var responseStream = response.GetResponseStream();
    //
    //         if (responseStream == null)
    //             throw new Exception("Order() error - No response returned.");
    //
    //         using var reader = new StreamReader(responseStream);
    //         {
    //             order = (Order) JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Order), new StringEnumConverter());
    //         }
    //     }
    //     catch (Exception ex)
    //     {
    //         LogHelper.WriteToFile(ex.Message + Environment.NewLine + ex.StackTrace);
    //     }
    //
    //     return order;
    // }
    //
    // public Order GetOrder(string token, string id)
    // {
    //     try
    //     {
    //         var request = (HttpWebRequest) WebRequest.Create($"{SettingsHelper.RobinhoodUrl}/orders/{id}/");
    //         request.Method = "GET";
    //         request.Accept = "*/*";
    //         request.Headers.Add("Authorization", $"Bearer {token}");
    //
    //         using var response = (HttpWebResponse) request.GetResponse();
    //         var stream = response.GetResponseStream();
    //
    //         if (stream == null)
    //             throw new Exception("GetOrder() error - No response returned.");
    //
    //         using var reader = new StreamReader(stream);
    //         return (Order) JsonConvert.DeserializeObject(reader.ReadToEnd(), typeof(Order),
    //             new StringEnumConverter());
    //     }
    //     catch (Exception ex)
    //     {
    //         LogHelper.WriteToFile($"{ex.Message}{Environment.NewLine}{ex.StackTrace}");
    //         return new Order {AveragePrice = 1};
    //     }
    // }

    public async Task<List<Quote>> GetQuotesAsync(string token,
        List<string> symbols,
        CancellationToken cancellationToken)
    {
        using var httpClient = _httpClientFactory.CreateClient();
        //httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);

        var response = await httpClient.GetAsync($"{_robinhoodConfiguration.BaseUrl}/quotes/?symbols={string.Join(",", symbols)}", cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        var jsonOptions = new JsonSerializerOptions
        {
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            PropertyNameCaseInsensitive = true
        };
        var result = JsonSerializer.Deserialize<Quotes>(responseText, jsonOptions);

        return result?.Results?.ToList();
    }
}