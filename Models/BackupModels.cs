using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Registro de respaldo - Enterprise Database
    /// </summary>
    public class BackupRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string BackupId { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        public long SizeBytes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int? CreatedByUserId { get; set; }

        public bool IsCompressed { get; set; }

        public bool IsEncrypted { get; set; }

        [MaxLength(256)]
        public string? Checksum { get; set; }

        [MaxLength(50)]
        public string BackupType { get; set; } = "Full";

        [MaxLength(50)]
        public string Status { get; set; } = "Completed";

        public TimeSpan Duration { get; set; }

        public int RecordsCount { get; set; }

        [MaxLength(1000)]
        public string? ErrorMessage { get; set; }

        public bool IsVerified { get; set; }

        public DateTime? VerifiedAt { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedAt { get; set; }

        [MaxLength(500)]
        public string? DeletedReason { get; set; }

        // Campos para restauración
        public DateTime? RestoredAt { get; set; }

        public int? RestoredByUserId { get; set; }

        public bool IsRestored { get; set; }

        [MaxLength(1000)]
        public string? RestoreResult { get; set; }
    }

    /// <summary>
    /// Configuración de respaldo automático
    /// </summary>
    public class BackupConfiguration
    {
        [Key]
        public int Id { get; set; }

        public bool AutomaticBackupEnabled { get; set; }

        [MaxLength(50)]
        public string Frequency { get; set; } = "Daily";

        public TimeSpan TimeOfDay { get; set; } = TimeSpan.FromHours(2);

        public int? DayOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        public int RetentionDays { get; set; } = 30;

        [MaxLength(500)]
        public string? BackupLocation { get; set; }

        public bool Compress { get; set; } = true;

        public bool Encrypt { get; set; } = true;

        public bool IncludeAttachments { get; set; } = true;

        public DateTime? LastBackupAt { get; set; }

        public DateTime? NextBackupAt { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public int? UpdatedByUserId { get; set; }
    }
}
