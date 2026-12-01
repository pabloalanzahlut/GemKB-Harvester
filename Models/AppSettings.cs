using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// F-05: Processing Settings - Rutas personalizables
    /// </summary>
    public class ProcessingSettings
    {
        public string InputFolder { get; set; } = "data/transcriptions";
        public string OutputFolder { get; set; } = "outputs/transcript";
        public bool SecureMode { get; set; } = true;
        public bool OptimizeText { get; set; } = true;
        public long DiskSpaceWarningThresholdGb { get; set; } = 10;
        public long DiskSpaceCriticalThresholdGb { get; set; } = 5;
        public List<string> FavoriteChannels { get; set; } = new();
        public string BackupPath { get; set; } = "Backups";
    }

    public class FinancialSettings
    {
        public string ContextPath { get; set; } = "context";
        public string KbOutputPath { get; set; } = "knowledge";
        public string LegacyProtocolPath { get; set; } = "legacy";
        public decimal CriticalDebtThresholdPercent { get; set; } = 50;
        public decimal MinSavingsRatePercent { get; set; } = 10;
        public bool EncryptSensitiveFiles { get; set; } = true;
        public bool AutoTrackMonthly { get; set; } = true;
        public bool UseBusinessList { get; set; } = true;
        public List<string> Categories { get; set; } = new() { "Alimentación", "Transporte", "Vivienda", "Entretenimiento", "Salud", "Educación", "Servicios", "Inversiones", "Otros" };
    }

    /// <summary>
    /// F-05: Minimalista App Settings
    /// </summary>
    public class AppSettings
    {
        // General Settings
        public GeneralSettings General { get; set; } = new();
        
        // Theme & UI Settings
        public Dictionary<string, ThemeSettings> Themes { get; set; } = new();
        public UiSettings Ui { get; set; } = new();
        
        // AI & API Settings
        public AiSettings Ai { get; set; } = new();
        
        // Database Settings
        public DatabaseSettings Database { get; set; } = new();
        
        // Processing Settings
        public ProcessingSettings Processing { get; set; } = new();
        
        // Financial Settings
        public FinancialSettings Financial { get; set; } = new();
        
        // F-05: Monitoring Settings
        public MonitoringSettings Monitoring { get; set; } = new();
        
        // F-05: API Keys (encrypted storage)
        public ApiKeySettings ApiKeys { get; set; } = new();
    }

    public class GeneralSettings
    {
        public bool BackupEnabled { get; set; } = true;
        public string AutoBackupPath { get; set; } = string.Empty;
        public string LogLevel { get; set; } = "Info";
        public string ChecksumsFile { get; set; } = "checksums.json";
    }

    public class ThemeSettings
    {
        public string InputFolder { get; set; } = string.Empty;
        public string OutputKbFolder { get; set; } = string.Empty;
        public List<string> BlacklistWords { get; set; } = new();
    }

    /// <summary>
    /// F-05: UI Settings with Theme support
    /// </summary>
    public class UiSettings
    {
        public bool DarkMode { get; set; } = true;
        public bool ToastNotifications { get; set; } = true;
        public bool SoundOnSuccess { get; set; } = false;
        public string Language { get; set; } = "Español";
        public bool CompactNavigation { get; set; } = true; // F-01: Navigation mode
    }

    public class AiSettings
    {
        public string OllamaUrl { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string OllamaPath { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 60;
        public bool FallbackEnabled { get; set; } = true;
    }

    public class DatabaseSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// F-05: Monitoring Settings - Intervalo de monitoreo
    /// </summary>
    public class MonitoringSettings
    {
        /// <summary>
        /// Intervalo de monitoreo en minutos
        /// </summary>
        public int MonitorIntervalMinutes { get; set; } = 5;
        
        /// <summary>
        /// Habilitar monitoreo automático
        /// </summary>
        public bool AutoMonitorEnabled { get; set; } = true;
        
        /// <summary>
        /// Alertar cuando el espacio en disco es bajo
        /// </summary>
        public bool DiskSpaceAlerts { get; set; } = true;
    }

    /// <summary>
    /// F-05: API Key Settings - Almacenamiento encriptado
    /// </summary>
    public class ApiKeySettings
    {
        /// <summary>
        /// Clave de API encriptada (AES-256-GCM)
        /// </summary>
        public string EncryptedApiKey { get; set; } = string.Empty;
        
        /// <summary>
        /// Indica si hay una clave API almacenada
        /// </summary>
        public bool HasStoredKey { get; set; } = false;
        
        /// <summary>
        /// Fecha de última actualización
        /// </summary>
        public string LastUpdated { get; set; } = string.Empty;
        
        /// <summary>
        /// Descripción de la clave (opcional)
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }
}