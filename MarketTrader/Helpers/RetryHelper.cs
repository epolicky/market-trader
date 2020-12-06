namespace MarketTrader.WorkerService.Helpers
{
    using System;
    using System.IO;
    using System.Net;
    using System.Threading.Tasks;

    namespace Sandhills.Telematics.API.Helpers
    {
        public static class RetryHelper
        {
            public static T Execute<T>(
            Func<T> action,
            int retryIntervalMS,
            int maxAttemptCount = 3)
            {
                var exception = new Exception("Default RetryHelper Exception");

                for (int i = 0; i < maxAttemptCount; i++)
                {
                    try
                    {
                        if (i > 0)
                            Task.Run(() => Task.Delay(retryIntervalMS)).Wait();

                        return action();
                    }
                    catch (WebException we)
                    {
                        if (i == maxAttemptCount - 1)
                        {
                            string responseStream = new StreamReader(we.Response?.GetResponseStream())?.ReadToEnd();
                            exception = new Exception($"Response URI: {we?.Response?.ResponseUri} {Environment.NewLine} Response Message: {responseStream} {Environment.NewLine} {we.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        if (i == maxAttemptCount - 1)
                        {
                            exception = ex;
                        }
                    }
                }

                throw exception;
            }
        }
    }
}