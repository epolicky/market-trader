using System.Collections.Concurrent;

namespace MarketTrader.WorkerService.DataModels
{
    public class FixedSizedQueue<T>(int size) : ConcurrentQueue<T>
    {
        private readonly object _syncObject = new object();

        private int Size { get; } = size;

        public new void Enqueue(T obj)
        {
            base.Enqueue(obj);
            lock (_syncObject)
            {
                while (Count > Size)
                {
                    TryDequeue(out _);
                }
            }
        }
    }
}