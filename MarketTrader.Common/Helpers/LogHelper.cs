using System;
using System.IO;

namespace MarketTrader.Common.Helpers
{
    public static class LogHelper
    {
        private static readonly object SyncLock = new object();

        public static void WriteToFile(string message, bool consoleOnly = false, bool textFileOnly = false)
        {
            lock (SyncLock)
            {
                if (!consoleOnly)
                {
                    var filePath = $@"{AppDomain.CurrentDomain.BaseDirectory}ErrorLog.txt";
                    if (!File.Exists(filePath))
                        File.Create(filePath);

                    using var file = new StreamWriter(filePath, true);
                    file.WriteLine(message);
                }

                if (!textFileOnly)
                    Console.WriteLine(message);
            }
        }
    }
}