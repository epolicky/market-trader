using System;
using System.IO;

namespace MarketTrader.WorkerService.Helpers
{
    public static class LogHelper
    {
        public static object syncLock = new object();
        public static void WriteToFile(string message, bool consoleOnly = false)
        {
            try
            {
                lock (syncLock)
                {
                    if (!consoleOnly)
                    {
                        string filePath = @"C:\Users\ejpol\Desktop\MarketTrader\ErrorLog.txt";
                        if (!File.Exists(filePath))
                            File.Create(filePath);

                        using (var file = new StreamWriter(filePath, true))
                            file.WriteLine(message);
                    }

                    Console.WriteLine(message);
                }
            }
            catch (Exception)
            {
                var test = "";
            }

        }
    }
}