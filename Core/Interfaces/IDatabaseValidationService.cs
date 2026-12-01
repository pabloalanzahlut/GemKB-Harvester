using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para servicio de validación de base de datos - Enterprise Quality
    /// </summary>
    public interface IDatabaseValidationService
    {
        /// <summary>
        /// Realiza una validación completa de la integridad de la base de datos
        /// </summary>
        Task<ValidationResult> ValidateIntegrityAsync();

        /// <summary>
        /// Valida la consistencia de datos específicos
        /// </summary>
        Task<ValidationResult> ValidateDataConsistencyAsync();

        /// <summary>
        /// Valida las restricciones de integridad referencial
        /// </summary>
        Task<ValidationResult> ValidateReferentialIntegrityAsync();

        /// <summary>
        /// Valida la integridad de índices
        /// </summary>
        Task<ValidationResult> ValidateIndexIntegrityAsync();

        /// <summary>
        /// Valida la integridad de transacciones financieras
        /// </summary>
        Task<ValidationResult> ValidateFinancialTransactionsAsync();

        /// <summary>
        /// Ejecuta todas las validaciones y genera un informe completo
        /// </summary>
        Task<ValidationReport> RunFullValidationAsync();

        /// <summary>
        /// Repara automáticamente los problemas detectados (donde sea seguro)
        /// </summary>
        Task<RepairResult> AutoRepairAsync(IEnumerable<ValidationIssue> issues);

        /// <summary>
        /// Obtiene el historial de validaciones
        /// </summary>
        Task<IEnumerable<ValidationReport>> GetValidationHistoryAsync(int count = 10);

        /// <summary>
        /// Programa validaciones automáticas
        /// </summary>
        Task ScheduleValidationAsync(ValidationSchedule schedule);
    }

    /// <summary>
    /// Problema detectado en validación
    /// </summary>
    public class ValidationIssue
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ValidationName { get; set; } = string.Empty;
        public ValidationSeverity Severity { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? TableName { get; set; }
        public string? RecordId { get; set; }
        public string? CurrentValue { get; set; }
        public string? ExpectedValue { get; set; }
        public string? SuggestedAction { get; set; }
        public bool IsAutoRepairable { get; set; }
        public DateTime DetectedAt { get; set; }
    }

    /// <summary>
    /// Severidad del problema
    /// </summary>
    public enum ValidationSeverity
    {
        Info,
        Warning,
        Critical,
        Fatal
    }

    /// <summary>
    /// Informe completo de validación
    /// </summary>
    public class ValidationReport
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public DateTime GeneratedAt { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public List<ValidationResult> Results { get; set; } = new List<ValidationResult>();
        public bool IsValidOverall => Results.All(r => r.IsValid);
        public int TotalIssues => Results.Sum(r => r.IssuesFound);
        public int TotalCritical => Results.Sum(r => r.CriticalIssues);
        public int TotalWarnings => Results.Sum(r => r.WarningIssues);
        public string Summary { get; set; } = string.Empty;
        public List<string> Recommendations { get; set; } = new List<string>();
    }

    /// <summary>
    /// Resultado de reparación
    /// </summary>
    public class RepairResult
    {
        public bool Success { get; set; }
        public int IssuesRepaired { get; set; }
        public int IssuesFailed { get; set; }
        public List<string> RepairedIssues { get; set; } = new List<string>();
        public List<string> FailedIssues { get; set; } = new List<string>();
        public string? ErrorMessage { get; set; }
        public DateTime CompletedAt { get; set; }
    }

    /// <summary>
    /// Programación de validación
    /// </summary>
    public class ValidationSchedule
    {
        public bool Enabled { get; set; }
        public ValidationFrequency Frequency { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public bool AutoRepair { get; set; } = false;
        public bool SendNotifications { get; set; } = true;
    }

    /// <summary>
    /// Frecuencia de validación
    /// </summary>
    public enum ValidationFrequency
    {
        Daily,
        Weekly,
        Monthly,
        OnStartup
    }

    /// <summary>
    /// Categorías de validación
    /// </summary>
    public static class ValidationCategories
    {
        public const string Integrity = "Integrity";
        public const string Consistency = "Consistency";
        public const string Referential = "Referential";
        public const string BusinessRules = "BusinessRules";
        public const string Performance = "Performance";
        public const string Security = "Security";
    }
}
