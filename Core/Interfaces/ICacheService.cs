using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para el servicio de caché - Enterprise Pattern
    /// Provee operaciones de caché con expiración y invalidación
    /// </summary>
    public interface ICacheService
    {
        /// <summary>
        /// Obtiene un valor del caché o lo crea si no existe
        /// </summary>
        Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);

        /// <summary>
        /// Obtiene un valor del caché
        /// </summary>
        Task<T?> GetAsync<T>(string key);

        /// <summary>
        /// Almacena un valor en el caché
        /// </summary>
        Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);

        /// <summary>
        /// Elimina un valor del caché
        /// </summary>
        Task RemoveAsync(string key);

        /// <summary>
        /// Elimina múltiples valores del caché por patrón
        /// </summary>
        Task RemoveByPatternAsync(string pattern);

        /// <summary>
        /// Limpia todo el caché
        /// </summary>
        Task ClearAsync();

        /// <summary>
        /// Verifica si existe una clave en el caché
        /// </summary>
        Task<bool> ExistsAsync(string key);

        /// <summary>
        /// Refresca la expiración de una clave
        /// </summary>
        Task RefreshAsync(string key);

        /// <summary>
        /// Obtiene estadísticas del caché
        /// </summary>
        Task<CacheStatistics> GetStatisticsAsync();
    }

    /// <summary>
    /// Estadísticas del caché
    /// </summary>
    public class CacheStatistics
    {
        public int TotalEntries { get; set; }
        public long MemoryUsedBytes { get; set; }
        public int Hits { get; set; }
        public int Misses { get; set; }
        public double HitRatio => Hits + Misses > 0 ? (double)Hits / (Hits + Misses) : 0;
        public DateTime LastReset { get; set; }
    }

    /// <summary>
    /// Claves de caché predefinidas para el sistema
    /// </summary>
    public static class CacheKeys
    {
        public static string DashboardMetrics(int userId) => $"dashboard:{userId}";
        public static string Transactions(int userId, int page) => $"transactions:{userId}:{page}";
        public static string FinancialSummary(int userId) => $"financial:summary:{userId}";
        public static string Categories(int userId) => $"categories:{userId}";
        public static string AuditLogs(int page) => $"audit:logs:{page}";
        public static string UserRoles(int userId) => $"user:roles:{userId}";
        public static string Permissions(string role) => $"role:permissions:{role}";
        public static string BackupStatus => "backup:status";
        public static string SystemStatus => "system:status";
    }
}
