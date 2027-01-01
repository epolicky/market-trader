namespace MarketTrader.WorkerService.Helpers
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    namespace MarketTrader.WorkerService.Helpers
    {
        public static class RetryHelper
        {
            public static T Execute<T>(
                Func<T> action,
                int retryIntervalMs,
                int maxAttemptCount = 3)
            {
                var exception = new Exception("Default RetryHelper Exception");

                for (var i = 0; i < maxAttemptCount; i++)
                {
                    try
                    {
                        if (i > 0)
                            Task.Run(() => Task.Delay(10000)).Wait();

                        return action();
                    }
                    catch (WebException we)
                    {
                        if (i == maxAttemptCount - 1)
                        {
                            if (we.Response == null)
                                throw new Exception("Response is null somehow.");

                            var stream = we.Response.GetResponseStream();

                            if (stream == null)
                                throw new Exception(
                                    $"Response URI: {we.Response.ResponseUri} {Environment.NewLine} Response Message: stream is null");

                            var responseStream = new StreamReader(stream).ReadToEnd();
                            exception = new Exception(
                                $"Response URI: {we.Response.ResponseUri} {Environment.NewLine} Response Message: {responseStream} {Environment.NewLine} {we.Message}");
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

            public static async Task<T> ExecuteAsync<T>(
                Func<Task<T>> action,
                int retryIntervalMs,
                CancellationToken cancellationToken,
                int maxAttemptCount = 3,
                TimeProvider timeProvider = null)
            {
                var exception = new Exception("Default RetryHelper Exception");

                for (var i = 0; i < maxAttemptCount; i++)
                {
                    try
                    {
                        if (i > 0)
                            await Task.Delay(TimeSpan.FromMilliseconds(retryIntervalMs), timeProvider ?? TimeProvider.System, cancellationToken);

                        return await action();
                    }
                    catch (HttpRequestException hre)
                    {
                        if (i == maxAttemptCount - 1)
                        {
                            exception = new Exception(
                                $"HTTP Request failed: {hre.Message} {Environment.NewLine} {hre.StackTrace}");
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