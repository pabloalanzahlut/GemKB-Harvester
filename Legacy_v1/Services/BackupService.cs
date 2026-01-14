using System;
using System.IO;
using System.IO.Compression;
using GemKBHarvester.Models;

namespace GemKBHarvester.Services
{
    public static class BackupService
    {
        public static string CreateFullBackup(AppSettings settings)
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupDir = settings.General.AutoBackupPath;
            if (string.IsNullOrEmpty(backupDir))
            {
                backupDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
            }
            Directory.CreateDirectory(backupDir);

            string zipPath = Path.Combine(backupDir, $"GemKB_Backup_{timestamp}.zip");
            
            string tempFolder = Path.Combine(Path.GetTempPath(), "GemKB_Backup_" + Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempFolder);

            try
            {
                foreach (var themeKeyValue in settings.Themes)
                {
                    var theme = themeKeyValue.Value;
                    if (Directory.Exists(theme.OutputKbFolder))
                    {
                        string dest = Path.Combine(tempFolder, "KBs", themeKeyValue.Key);
                        Directory.CreateDirectory(dest);
                        CopyDirectory(theme.OutputKbFolder, dest);
                    }
                }

                // Config
                string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                if (File.Exists(settingsPath))
                {
                    File.Copy(settingsPath, Path.Combine(tempFolder, "settings.json"));
                }

                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(tempFolder, zipPath);
                return zipPath;
            }
            finally
            {
                if (Directory.Exists(tempFolder)) Directory.Delete(tempFolder, true);
            }
        }

        public static string CreateDifferentialBackup(AppSettings settings, DateTime since)
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupDir = settings.General.AutoBackupPath;
            if (string.IsNullOrEmpty(backupDir)) backupDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
            
            Directory.CreateDirectory(backupDir);
            string zipPath = Path.Combine(backupDir, $"GemKB_Diff_{timestamp}.zip");

            using (var zipToOpen = new FileStream(zipPath, FileMode.Create))
            using (var archive = new ZipArchive(zipToOpen, ZipArchiveMode.Create))
            {
                foreach (var themeKeyValue in settings.Themes)
                {
                    var theme = themeKeyValue.Value;
                    if (Directory.Exists(theme.OutputKbFolder))
                    {
                        var files = Directory.GetFiles(theme.OutputKbFolder, "*.*", SearchOption.AllDirectories);
                        foreach (var file in files)
                        {
                            var fileInfo = new FileInfo(file);
                            if (fileInfo.LastWriteTime > since)
                            {
                                string entryName = Path.Combine("KBs", themeKeyValue.Key, Path.GetRelativePath(theme.OutputKbFolder, file));
                                archive.CreateEntryFromFile(file, entryName);
                            }
                        }
                    }
                }

                // Always include settings in differential to ensure context
                string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                if (File.Exists(settingsPath))
                {
                    archive.CreateEntryFromFile(settingsPath, "settings.json");
                }
            }

            return zipPath;
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            foreach (string dirPath in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(dirPath.Replace(sourceDir, destinationDir));
            }
            foreach (string newPath in Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories))
            {
                File.Copy(newPath, newPath.Replace(sourceDir, destinationDir), true);
            }
        }

        public static void PanicSecure(AppSettings settings)
        {
            // First, backup
            CreateFullBackup(settings);

            // In a real "Panic" mode, we might want to encrypt or move files.
            // For now, let's just ensure everything is backed up and perhaps clear processed folders.
            foreach (var theme in settings.Themes.Values)
            {
                string processedFolder = Path.Combine(theme.InputFolder, "processed");
                if (Directory.Exists(processedFolder))
                {
                    Directory.Delete(processedFolder, true);
                    Directory.CreateDirectory(processedFolder);
                }
            }
        }
    }
}
