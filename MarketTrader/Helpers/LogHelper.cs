using System;
using System.IO;

namespace MarketTrader.WorkerService.Helpers
{
    public static class LogHelper
    {
        public static object syncLock = new object();
        public static void WriteToFile(string message, bool consoleOnly = false, bool textFileOnly = false)
        {
            try
            {
                lock (syncLock)
                {
                    if (!consoleOnly)
                    {
                        string filePath = $@"{AppDomain.CurrentDomain.BaseDirectory}ErrorLog.txt";
                        if (!File.Exists(filePath))
                            File.Create(filePath);

                        using (var file = new StreamWriter(filePath, true))
                            file.WriteLine(message);
                    }

                    if (!textFileOnly)
                        Console.WriteLine(message);
                }
            }
            catch (Exception ex)
            {
                var test = "";
            }

        }
    }
}