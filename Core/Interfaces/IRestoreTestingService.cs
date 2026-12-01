using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para servicio de prueba de restauración - Enterprise Disaster Recovery
    /// </summary>
    public interface IRestoreTestingService
    {
        /// <summary>
        /// Ejecuta una prueba completa de restauración
        /// </summary>
        Task<RestoreTestResult> TestRestoreAsync(string backupId);

        /// <summary>
        /// Ejecuta una prueba de restauración sin afectar la base de datos actual
        /// </summary>
        Task<RestoreTestResult> TestRestoreDryRunAsync(string backupId);

        /// <summary>
        /// Valida que un respaldo pueda ser restaurado
        /// </summary>
        Task<ValidationResult> ValidateBackupRestoreableAsync(string backupId);

        /// <summary>
        /// Genera un informe de prueba de restauración
        /// </summary>
        Task<RestoreTestReport> GenerateTestReportAsync(string testId);

        /// <summary>
        /// Obtiene el historial de pruebas de restauración
        /// </summary>
        Task<IEnumerable<RestoreTestResult>> GetTestHistoryAsync(int count = 10);

        /// <summary>
        /// Programa pruebas de restauración automáticas
        /// </summary>
        Task ScheduleRestoreTestsAsync(RestoreTestSchedule schedule);

        /// <summary>
        /// Cancela pruebas programadas
        /// </summary>
        Task CancelScheduledTestsAsync();

        /// <summary>
        /// Compara datos entre respaldo y base de datos actual
        /// </summary>
        Task<DataComparisonResult> CompareDataAsync(string backupId);

        /// <summary>
        /// Mide el tiempo de restauración (RTO)
        /// </summary>
        Task<RTOMetrics> MeasureRTOAsync(string backupId);

        /// <summary>
        /// Verifica el punto de recuperación objetivo (RPO)
        /// </summary>
        Task<RPOMetrics> VerifyRPOAsync();

        /// <summary>
        /// Obtiene el estado actual del servicio
        /// </summary>
        Task<RestoreTestingStatus> GetStatusAsync();
    }

    /// <summary>
    /// Resultado de una prueba de restauración
    /// </summary>
    public class RestoreTestResult
    {
        public string TestId { get; set; } = Guid.NewGuid().ToString();
        public string BackupId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime CompletedAt { get; set; }
        public TimeSpan Duration { get; set; }
        public RestoreTestPhase Phase { get; set; }
        public string? ErrorMessage { get; set; }
        public List<RestoreTestStep> Steps { get; set; } = new List<RestoreTestStep>();
        public int TotalRecords { get; set; }
        public long DataSizeBytes { get; set; }
        public bool IsDryRun { get; set; }
    }

    /// <summary>
    /// Paso de prueba de restauración
    /// </summary>
    public class RestoreTestStep
    {
        public string Name { get; set; } = string.Empty;
        public bool Success { get; set; }
        public TimeSpan Duration { get; set; }
        public string? ErrorMessage { get; set; }
        public string? Details { get; set; }
    }

    /// <summary>
    /// Fase de prueba de restauración
    /// </summary>
    public enum RestoreTestPhase
    {
        NotStarted,
        ValidatingBackup,
        PreparingEnvironment,
        RestoringData,
        VerifyingIntegrity,
        TestingQueries,
        ComparingData,
        CleaningUp,
        Completed,
        Failed
    }

    /// <summary>
    /// Informe de prueba de restauración
    /// </summary>
    public class RestoreTestReport
    {
        public string ReportId { get; set; } = string.Empty;
        public string TestId { get; set; } = string.Empty;
        public DateTime GeneratedAt { get; set; }
        public RestoreTestResult Result { get; set; } = new RestoreTestResult();
        public RTOMetrics RtoMetrics { get; set; } = new RTOMetrics();
        public RPOMetrics RpoMetrics { get; set; } = new RPOMetrics();
        public DataComparisonResult? ComparisonResult { get; set; }
        public string Summary { get; set; } = string.Empty;
        public List<string> Recommendations { get; set; } = new List<string>();
        public bool PassesDRRequirements { get; set; }
    }

    /// <summary>
    /// Métricas de RTO (Recovery Time Objective)
    /// </summary>
    public class RTOMetrics
    {
        public TimeSpan MeasuredRTO { get; set; }
        public TimeSpan TargetRTO { get; set; }
        public bool MeetsTarget => MeasuredRTO <= TargetRTO;
        public TimeSpan BackupRestoreTime { get; set; }
        public TimeSpan VerificationTime { get; set; }
        public TimeSpan ApplicationStartupTime { get; set; }
    }

    /// <summary>
    /// Métricas de RPO (Recovery Point Objective)
    /// </summary>
    public class RPOMetrics
    {
        public TimeSpan CurrentRPO { get; set; }
        public TimeSpan TargetRPO { get; set; }
        public bool MeetsTarget => CurrentRPO <= TargetRPO;
        public DateTime LastBackupTime { get; set; }
        public TimeSpan DataLossWindow { get; set; }
    }

    /// <summary>
    /// Resultado de comparación de datos
    /// </summary>
    public class DataComparisonResult
    {
        public bool AreEqual { get; set; }
        public int TotalRecordsInBackup { get; set; }
        public int TotalRecordsInCurrent { get; set; }
        public int MatchingRecords { get; set; }
        public int DifferentRecords { get; set; }
        public int RecordsOnlyInBackup { get; set; }
        public int RecordsOnlyInCurrent { get; set; }
        public List<DataDifference> Differences { get; set; } = new List<DataDifference>();
    }

    /// <summary>
    /// Diferencia de datos
    /// </summary>
    public class DataDifference
    {
        public string TableName { get; set; } = string.Empty;
        public string RecordId { get; set; } = string.Empty;
        public string FieldName { get; set; } = string.Empty;
        public string? BackupValue { get; set; }
        public string? CurrentValue { get; set; }
        public DifferenceType Type { get; set; }
    }

    /// <summary>
    /// Tipo de diferencia
    /// </summary>
    public enum DifferenceType
    {
        ValueChanged,
        RecordMissingInCurrent,
        RecordMissingInBackup,
        SchemaDifference
    }

    /// <summary>
    /// Programación de pruebas de restauración
    /// </summary>
    public class RestoreTestSchedule
    {
        public bool Enabled { get; set; }
        public RestoreTestFrequency Frequency { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public int DayOfWeek { get; set; } // 0-6 para semanal
        public bool DryRunOnly { get; set; } = true;
        public TimeSpan TargetRTO { get; set; } = TimeSpan.FromHours(4);
        public TimeSpan TargetRPO { get; set; } = TimeSpan.FromHours(24);
        public bool GenerateReport { get; set; } = true;
    }

    /// <summary>
    /// Frecuencia de pruebas
    /// </summary>
    public enum RestoreTestFrequency
    {
        Weekly,
        Monthly,
        Quarterly,
        OnDemand
    }

    /// <summary>
    /// Estado del servicio de pruebas
    /// </summary>
    public class RestoreTestingStatus
    {
        public bool IsActive { get; set; }
        public DateTime? LastTestAt { get; set; }
        public DateTime? NextScheduledTestAt { get; set; }
        public int TotalTestsRun { get; set; }
        public int SuccessfulTests { get; set; }
        public int FailedTests { get; set; }
        public bool IsTestInProgress { get; set; }
        public string? CurrentOperation { get; set; }
        public double? ProgressPercent { get; set; }
    }
}
