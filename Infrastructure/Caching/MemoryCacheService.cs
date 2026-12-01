using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Timer = System.Timers.Timer;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Infrastructure.Caching
{
    /// <summary>
    /// Implementación del servicio de caché en memoria - Enterprise Pattern
    /// Soporta expiración, invalidación por patrón y estadísticas
    /// </summary>
    public class MemoryCacheService : ICacheService, IDisposable
    {
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
        private readonly Timer _cleanupTimer;
        private readonly object _statsLock = new();
        private CacheStatistics _statistics;

        public MemoryCacheService()
        {
            _statistics = new CacheStatistics
            {
                LastReset = DateTime.UtcNow
            };

            // Limpiar entradas expiradas cada 5 minutos
            _cleanupTimer = new Timer(300000);
            _cleanupTimer.Elapsed += (s, e) => CleanupExpiredEntries();
            _cleanupTimer.Start();
        }

        public Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
        {
            if (_cache.TryGetValue(key, out var entry) && !entry.IsExpired)
            {
                entry.LastAccessed = DateTime.UtcNow;
                IncrementHits();
                return Task.FromResult((T?)entry.Value);
            }

            IncrementMisses();
            return CreateEntryAsync(key, factory, expiration);
        }

        public Task<T?> GetAsync<T>(string key)
        {
            if (_cache.TryGetValue(key, out var entry) && !entry.IsExpired)
            {
                entry.LastAccessed = DateTime.UtcNow;
                IncrementHits();
                return Task.FromResult((T?)entry.Value);
            }

            IncrementMisses();
            return Task.FromResult(default(T));
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            var entry = new CacheEntry
            {
                Key = key,
                Value = value,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiration.HasValue ? DateTime.UtcNow.Add(expiration.Value) : null
            };

            _cache.AddOrUpdate(key, entry, (k, old) => entry);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            _cache.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task RemoveByPatternAsync(string pattern)
        {
            var regex = new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var keysToRemove = _cache.Keys.Where(k => regex.IsMatch(k)).ToList();

            foreach (var key in keysToRemove)
            {
                _cache.TryRemove(key, out _);
            }

            return Task.CompletedTask;
        }

        public Task ClearAsync()
        {
            _cache.Clear();
            ResetStatistics();
            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(string key)
        {
            var exists = _cache.TryGetValue(key, out var entry) && !entry.IsExpired;
            return Task.FromResult(exists);
        }

        public Task RefreshAsync(string key)
        {
            if (_cache.TryGetValue(key, out var entry))
            {
                entry.LastAccessed = DateTime.UtcNow;
            }
            return Task.CompletedTask;
        }

        public Task<CacheStatistics> GetStatisticsAsync()
        {
            lock (_statsLock)
            {
                var stats = new CacheStatistics
                {
                    TotalEntries = _cache.Count,
                    MemoryUsedBytes = EstimateMemoryUsage(),
                    Hits = _statistics.Hits,
                    Misses = _statistics.Misses,
                    LastReset = _statistics.LastReset
                };
                return Task.FromResult(stats);
            }
        }

        private async Task<T?> CreateEntryAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration)
        {
            var value = await factory();
            if (value != null)
            {
                await SetAsync(key, value, expiration);
            }
            return value;
        }

        private void CleanupExpiredEntries()
        {
            var expiredKeys = _cache
                .Where(kvp => kvp.Value.IsExpired)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                _cache.TryRemove(key, out _);
            }
        }

        private void IncrementHits()
        {
            lock (_statsLock)
            {
                _statistics.Hits++;
            }
        }

        private void IncrementMisses()
        {
            lock (_statsLock)
            {
                _statistics.Misses++;
            }
        }

        private void ResetStatistics()
        {
            lock (_statsLock)
            {
                _statistics = new CacheStatistics
                {
                    LastReset = DateTime.UtcNow
                };
            }
        }

        private long EstimateMemoryUsage()
        {
            // Estimación básica: 100 bytes por entrada + tamaño del valor
            return _cache.Count * 100;
        }

        public void Dispose()
        {
            _cleanupTimer?.Stop();
            _cleanupTimer?.Dispose();
            _cache?.Clear();
        }

        /// <summary>
        /// Entrada del caché
        /// </summary>
        private class CacheEntry
        {
            public string Key { get; set; } = string.Empty;
            public object? Value { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? ExpiresAt { get; set; }
            public DateTime LastAccessed { get; set; }

            public bool IsExpired => ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;
        }
    }
}
