using System.Collections.Concurrent;
using System.Collections.Generic;

namespace MarketTrader.WorkerService.Helpers
{
    public static class ExtensionHelper
    {
        public static void AddRange<T>(this ConcurrentBag<T> @this, IEnumerable<T> toAdd)
        {
            foreach (var element in toAdd)
            {
                @this.Add(element);
            }
        }

        public static void AddRange<T>(this HashSet<T> @this, IEnumerable<T> toAdd)
        {
            foreach (var element in toAdd)
            {
                @this.Add(element);
            }
        }
        //
        // public static double StandardDeviation(this List<double> values)
        // {
        //     if (values.Any())
        //         return 0;
        //             
        //     var avg = values.Average();
        //
        //     // Perform the Sum of (value-avg)_2_2.      
        //     var sum = values.Sum(d => Math.Pow(d - avg, 2));
        //
        //     return Math.Sqrt(sum / (values.Count - 1));
        // }
        //
        // public static double StandardDeviation2(this List<double> values)
        // {
        //     var avg = values.Average();
        //     return Math.Sqrt(values.Average(v => Math.Pow(v - avg, 2)));
        // }
    }
}