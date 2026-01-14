using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Infrastructure.Data;

namespace GemKBHarvester.Infrastructure.Security
{
    public class SecurityService : ISecurityService
    {
        private readonly ISettingsService _settingsService;
        private readonly IAuditService _auditService;
        private readonly AppDbContext _dbContext;

        public SecurityService(ISettingsService settingsService, IAuditService auditService, AppDbContext dbContext)
        {
            _settingsService = settingsService;
            _auditService = auditService;
            _dbContext = dbContext;
        }

        public async Task<string> ExecutePanicAsync()
        {
            _auditService.LogWarning("PANIC BUTTON TRIGGERED - Initializing emergency backup.");
            
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupDir = _settingsService.Settings.General.AutoBackupPath;
            if (string.IsNullOrEmpty(backupDir))
            {
                backupDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backups");
            }
            Directory.CreateDirectory(backupDir);

            string zipPath = Path.Combine(backupDir, $"PANIC_BACKUP_{timestamp}.zip");
            string tempFolder = Path.Combine(Path.GetTempPath(), "GemKB_Panic_" + Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempFolder);

            try
            {
                // 1. Export Settings
                string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                if (File.Exists(settingsPath))
                    File.Copy(settingsPath, Path.Combine(tempFolder, "settings.json"));

                // 2. Export Knowledge Bases
                foreach (var theme in _settingsService.Settings.Themes)
                {
                    if (Directory.Exists(theme.Value.OutputKbFolder))
                    {
                        string themeDest = Path.Combine(tempFolder, "KB", theme.Key);
                        Directory.CreateDirectory(themeDest);
                        CopyDirectory(theme.Value.OutputKbFolder, themeDest);
                    }
                }

                // 3. Export Database Audit Logs (Sensitive)
                var logs = _dbContext.AuditLogs.ToList();
                string logsText = string.Join(Environment.NewLine, logs.Select(l => $"{l.Timestamp} | {l.Action} | {l.User} | {l.Details}"));
                await File.WriteAllTextAsync(Path.Combine(tempFolder, "audit_log_export.txt"), logsText);

                // 4. Create ZIP
                await Task.Run(() => ZipFile.CreateFromDirectory(tempFolder, zipPath));

                _auditService.LogAudit("Panic Backup Created", Environment.UserName, $"Backup saved to: {zipPath}");
                return zipPath;
            }
            catch (Exception ex)
            {
                _auditService.LogError("Panic Backup Failed", ex);
                throw;
            }
            finally
            {
                if (Directory.Exists(tempFolder)) Directory.Delete(tempFolder, true);
            }
        }

        public async Task<bool> PerformDataWipeAsync()
        {
            _auditService.LogWarning("DATA WIPE REQUESTED - Clearing sensitive processed files.");
            
            try
            {
                foreach (var theme in _settingsService.Settings.Themes.Values)
                {
                    string processedFolder = Path.Combine(theme.InputFolder, "processed");
                    if (Directory.Exists(processedFolder))
                    {
                        var files = Directory.GetFiles(processedFolder);
                        foreach (var file in files)
                        {
                            // Securely overwrite before deleting? (Optional "Enterprise" touch)
                            await File.WriteAllBytesAsync(file, new byte[new FileInfo(file).Length]);
                            File.Delete(file);
                        }
                    }
                }

                _auditService.LogAudit("Data Wipe Completed", Environment.UserName, "All processed temporary files cleared.");
                return true;
            }
            catch (Exception ex)
            {
                _auditService.LogError("Data Wipe Failed", ex);
                return false;
            }
        }

        private void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string dest = Path.Combine(destinationDir, Path.GetFileName(file));
                File.Copy(file, dest);
            }
            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                string dest = Path.Combine(destinationDir, Path.GetFileName(dir));
                CopyDirectory(dir, dest);
            }
        }
    }
}
