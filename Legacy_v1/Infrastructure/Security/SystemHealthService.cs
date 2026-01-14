using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Infrastructure.Data;
using GemKBHarvester.Models;
using GemKBHarvester.Utils;
using Microsoft.EntityFrameworkCore;

namespace GemKBHarvester.Infrastructure.Security
{
    public class SystemHealthService : ISystemHealthService
    {
        private readonly ISettingsService _settingsService;
        private readonly IAuditService _auditService;
        private readonly AppDbContext _dbContext;

        public SystemHealthService(ISettingsService settingsService, IAuditService auditService, AppDbContext dbContext)
        {
            _settingsService = settingsService;
            _auditService = auditService;
            _dbContext = dbContext;
        }

        public async Task<HealthReport> RunFullHealthCheckAsync()
        {
            var report = new HealthReport();
            _auditService.LogInformation("Starting full system health check...");

            try
            {
                // 1. Check Database
                report.DatabaseIntegrated = await _dbContext.Database.CanConnectAsync();
                if (!report.DatabaseIntegrated)
                {
                    report.Findings.Add("Critical: Database connection failed.");
                    report.IsHealthy = false;
                }

                // 2. Check KB Files Integrity
                foreach (var theme in _settingsService.Settings.Themes)
                {
                    await VerifyThemeHealthAsync(theme.Key, theme.Value, report);
                }

                // 3. Final verdict
                if (report.CorruptedFiles == 0 && report.DatabaseIntegrated)
                    report.IsHealthy = true;

                _auditService.LogInformation($"Health check completed. Status: {(report.IsHealthy ? "HEALTHY" : "COMPROMISED")}");
                return report;
            }
            catch (Exception ex)
            {
                _auditService.LogError("Health check failed with exception", ex);
                report.IsHealthy = false;
                report.Findings.Add($"Error: {ex.Message}");
                return report;
            }
        }

        public async Task<bool> RepairIntegrityAsync()
        {
            _auditService.LogWarning("Integrity repair requested. Recalculating all checksums.");
            try
            {
                foreach (var theme in _settingsService.Settings.Themes)
                {
                    if (!Directory.Exists(theme.Value.OutputKbFolder)) continue;

                    var files = Directory.GetFiles(theme.Value.OutputKbFolder, "*.json")
                                         .Where(f => !f.EndsWith(_settingsService.Settings.General.ChecksumsFile))
                                         .ToList();

                    var manifest = new ChecksumManifest();
                    foreach (var file in files)
                    {
                        string hash = Hashing.ComputeFileHash(file);
                        manifest.Entries[Path.GetFileName(file)] = new ChecksumEntry 
                        { 
                            Checksum = hash, 
                            LastVerified = DateTime.Now,
                            LastModified = DateTime.Now
                        };
                    }

                    string manifestPath = Path.Combine(theme.Value.OutputKbFolder, _settingsService.Settings.General.ChecksumsFile);
                    string json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
                    await File.WriteAllTextAsync(manifestPath, json);
                }

                _auditService.LogAudit("Integrity Repaired", Environment.UserName, "All KB checksums have been updated.");
                return true;
            }
            catch (Exception ex)
            {
                _auditService.LogError("Integrity repair failed", ex);
                return false;
            }
        }

        private async Task VerifyThemeHealthAsync(string themeName, ThemeSettings config, HealthReport report)
        {
            if (!Directory.Exists(config.OutputKbFolder)) return;

            string manifestPath = Path.Combine(config.OutputKbFolder, _settingsService.Settings.General.ChecksumsFile);
            if (!File.Exists(manifestPath))
            {
                report.Findings.Add($"Warning: Manifest missing for theme '{themeName}'.");
                return;
            }

            try
            {
                var manifestJson = await File.ReadAllTextAsync(manifestPath);
                var manifest = JsonSerializer.Deserialize<ChecksumManifest>(manifestJson);
                
                var files = Directory.GetFiles(config.OutputKbFolder, "*.json")
                                     .Where(f => !f.EndsWith(_settingsService.Settings.General.ChecksumsFile))
                                     .ToList();

                foreach (var file in files)
                {
                    report.FilesChecked++;
                    string fileName = Path.GetFileName(file);
                    if (manifest != null && manifest.Entries.TryGetValue(fileName, out var entry))
                    {
                        string currentHash = Hashing.ComputeFileHash(file);
                        if (currentHash != entry.Checksum)
                        {
                            report.CorruptedFiles++;
                            report.Findings.Add($"Corrupted: {fileName} in theme '{themeName}' (Hash Mismatch).");
                        }
                    }
                    else
                    {
                        report.Findings.Add($"Unregistered: {fileName} in theme '{themeName}' (Not in manifest).");
                    }
                }
            }
            catch (Exception ex)
            {
                report.Findings.Add($"Error reading manifest for '{themeName}': {ex.Message}");
            }
        }
    }
}
