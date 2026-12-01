using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para servicio de respaldo automático - Enterprise Database
    /// </summary>
    public interface IBackupService
    {
        /// <summary>
        /// Crea un respaldo completo de la base de datos
        /// </summary>
        Task<BackupResult> CreateBackupAsync(BackupOptions options);

        /// <summary>
        /// Crea un respaldo automático según configuración
        /// </summary>
        Task<BackupResult> CreateAutomaticBackupAsync();

        /// <summary>
        /// Lista todos los respaldos disponibles
        /// </summary>
        Task<IEnumerable<BackupInfo>> ListBackupsAsync();

        /// <summary>
        /// Obtiene información de un respaldo específico
        /// </summary>
        Task<BackupInfo?> GetBackupInfoAsync(string backupId);

        /// <summary>
        /// Restaura la base de datos desde un respaldo
        /// </summary>
        Task<RestoreResult> RestoreBackupAsync(string backupId, RestoreOptions options);

        /// <summary>
        /// Elimina un respaldo
        /// </summary>
        Task<bool> DeleteBackupAsync(string backupId);

        /// <summary>
        /// Verifica la integridad de un respaldo
        /// </summary>
        Task<bool> VerifyBackupAsync(string backupId);

        /// <summary>
        /// Exporta un respaldo a ubicación externa
        /// </summary>
        Task<bool> ExportBackupAsync(string backupId, string destinationPath);

        /// <summary>
        /// Programa respaldos automáticos
        /// </summary>
        Task ScheduleBackupAsync(BackupSchedule schedule);

        /// <summary>
        /// Cancela respaldos programados
        /// </summary>
        Task CancelScheduledBackupAsync();

        /// <summary>
        /// Obtiene el estado actual del servicio de respaldo
        /// </summary>
        Task<BackupStatus> GetStatusAsync();
    }

    /// <summary>
    /// Opciones para crear un respaldo
    /// </summary>
    public class BackupOptions
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public bool Compress { get; set; } = true;
        public bool Encrypt { get; set; } = true;
        public bool IncludeAttachments { get; set; } = true;
        public string? CustomLocation { get; set; }
    }

    /// <summary>
    /// Opciones para restaurar un respaldo
    /// </summary>
    public class RestoreOptions
    {
        public bool VerifyBeforeRestore { get; set; } = true;
        public bool CreateBackupBeforeRestore { get; set; } = true;
        public bool DryRun { get; set; } = false;
        public DateTime? TargetDate { get; set; }
    }

    /// <summary>
    /// Resultado de una operación de respaldo
    /// </summary>
    public class BackupResult
    {
        public bool Success { get; set; }
        public string BackupId { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime CreatedAt { get; set; }
        public TimeSpan Duration { get; set; }
        public string? ErrorMessage { get; set; }
        public string? Checksum { get; set; }
    }

    /// <summary>
    /// Resultado de una operación de restauración
    /// </summary>
    public class RestoreResult
    {
        public bool Success { get; set; }
        public string BackupId { get; set; } = string.Empty;
        public DateTime RestoredAt { get; set; }
        public TimeSpan Duration { get; set; }
        public int RecordsRestored { get; set; }
        public string? ErrorMessage { get; set; }
        public string? PreRestoreBackupId { get; set; }
    }

    /// <summary>
    /// Información de un respaldo
    /// </summary>
    public class BackupInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsCompressed { get; set; }
        public bool IsEncrypted { get; set; }
        public string? Checksum { get; set; }
        public bool IsVerified { get; set; }
        public BackupType Type { get; set; }
    }

    /// <summary>
    /// Tipo de respaldo
    /// </summary>
    public enum BackupType
    {
        Full,
        Incremental,
        Differential,
        Automatic,
        Manual
    }

    /// <summary>
    /// Programación de respaldo
    /// </summary>
    public class BackupSchedule
    {
        public bool Enabled { get; set; }
        public BackupFrequency Frequency { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public int? DayOfWeek { get; set; } // 0-6 para semanal
        public int? DayOfMonth { get; set; } // 1-31 para mensual
        public int RetentionDays { get; set; } = 30;
        public string? BackupLocation { get; set; }
    }

    /// <summary>
    /// Frecuencia de respaldo
    /// </summary>
    public enum BackupFrequency
    {
        Daily,
        Weekly,
        Monthly,
        OnChange
    }

    /// <summary>
    /// Estado del servicio de respaldo
    /// </summary>
    public class BackupStatus
    {
        public bool IsActive { get; set; }
        public DateTime? LastBackupAt { get; set; }
        public DateTime? NextScheduledBackupAt { get; set; }
        public int TotalBackups { get; set; }
        public long TotalSizeBytes { get; set; }
        public bool IsBackupInProgress { get; set; }
        public string? CurrentOperation { get; set; }
        public double? ProgressPercent { get; set; }
    }
}
