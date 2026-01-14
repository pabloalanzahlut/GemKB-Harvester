using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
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

    public class AppSettings
    {
        public GeneralSettings General { get; set; } = new();
        public Dictionary<string, ThemeSettings> Themes { get; set; } = new();
        public UiSettings Ui { get; set; } = new();
        public AiSettings Ai { get; set; } = new();
        public DatabaseSettings Database { get; set; } = new();
        public ProcessingSettings Processing { get; set; } = new();
        public FinancialSettings Financial { get; set; } = new();
    }

    public class GeneralSettings
    {
        public bool BackupEnabled { get; set; }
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

    public class UiSettings
    {
        public bool DarkMode { get; set; }
        public bool ToastNotifications { get; set; }
        public bool SoundOnSuccess { get; set; }
        public string Language { get; set; } = "Español";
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
}