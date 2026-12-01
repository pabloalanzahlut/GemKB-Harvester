using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public interface IDashboardCache
    {
        T? Get<T>(string key) where T : class;
        void Set<T>(string key, T value, TimeSpan? expiration = null) where T : class;
        void Remove(string key);
        void Clear();
        bool TryGet<T>(string key, out T? value) where T : class;
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null) where T : class;
    }

    public class DashboardCache : IDashboardCache
    {
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
        private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(5);
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private class CacheEntry
        {
            public object Value { get; set; } = null!;
            public DateTimeOffset Expiration { get; set; }
        }

        public T? Get<T>(string key) where T : class
        {
            TryGet(key, out var value);
            return value;
        }

        public void Set<T>(string key, T value, TimeSpan? expiration = null) where T : class
        {
            if (string.IsNullOrEmpty(key)) return;
            if (value == null) return;

            _cache.AddOrUpdate(key, _ => new CacheEntry
            {
                Value = value!,
                Expiration = DateTimeOffset.UtcNow.Add(expiration ?? _defaultExpiration)
            }, (_, existing) =>
            {
                existing.Value = value!;
                existing.Expiration = DateTimeOffset.UtcNow.Add(expiration ?? _defaultExpiration);
                return existing;
            });
        }

        public void Remove(string key)
        {
            _cache.TryRemove(key, out _);
        }

        public void Clear()
        {
            _cache.Clear();
        }

        public bool TryGet<T>(string key, out T? value) where T : class
        {
            value = null;
            
            if (string.IsNullOrEmpty(key)) return false;
            if (!_cache.TryGetValue(key, out var entry)) return false;
            if (entry.Expiration < DateTimeOffset.UtcNow)
            {
                _cache.TryRemove(key, out _);
                return false;
            }

            if (entry.Value is T typedValue)
            {
                value = typedValue;
                return true;
            }

            return false;
        }

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null) where T : class
        {
            if (TryGet(key, out var cached))
            {
                return cached;
            }

            await _semaphore.WaitAsync();
            try
            {
                if (TryGet(key, out cached))
                {
                    return cached;
                }

                var value = await factory();
                Set(key, value, expiration);
                return value;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public void InvalidateOnTransactionChange()
        {
            var keysToRemove = _cache.Keys.Where(k => 
                k.StartsWith("metrics_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("summary_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("chart_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("trend_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("projection_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("comparative_", StringComparison.OrdinalIgnoreCase) ||
                k == "all_transactions" ||
                k == "financial_summary" ||
                k == "cashflow_6m" ||
                k == "cashflow_12m" ||
                k == "trend_12m" ||
                k == "health_report" ||
                k == "fire_progress" ||
                k == "expense_breakdown"
            ).ToList();

            foreach (var key in keysToRemove)
            {
                Remove(key);
            }
        }
    }
}
