using System.Collections.Generic;

namespace GemKBHarvester.Models
{
    public class AppSettings
    {
        public GeneralSettings General { get; set; } = new();
        public Dictionary<string, ThemeSettings> Themes { get; set; } = new();
        public UiSettings Ui { get; set; } = new();
        public DatabaseSettings Database { get; set; } = new();
    }

    public class GeneralSettings
    {
        public bool BackupEnabled { get; set; } = true;
        public string AutoBackupPath { get; set; } = "";
        public string LogLevel { get; set; } = "Info";
        public string ChecksumsFile { get; set; } = "checksums.json";
    }

    public class ThemeSettings
    {
        public string InputFolder { get; set; } = "";
        public string OutputKbFolder { get; set; } = "";
        public List<string> BlacklistWords { get; set; } = new();
    }

    public class UiSettings
    {
        public bool DarkMode { get; set; } = true;
        public bool ToastNotifications { get; set; } = true;
        public bool SoundOnSuccess { get; set; } = false;
    }

    public class DatabaseSettings
    {
        public string ConnectionString { get; set; } = "Server=(localdb)\\mssqllocaldb;Database=GemKBHarvester;Trusted_Connection=True;";
        public string EncryptionKey { get; set; } = "DEFAULT_KEY";
    }
}