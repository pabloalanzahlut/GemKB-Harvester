using GemKBHarvester.Models;
using GemKBHarvester.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace GemKBHarvester.Services
{
    public class IntegrityService
    {
        public class HealthReport
        {
            public int TotalFiles { get; set; }
            public int ValidFiles { get; set; }
            public List<string> CorruptedFiles { get; set; } = new();
            public List<string> MissingFromManifest { get; set; } = new();
            public bool IsHealthy => CorruptedFiles.Count == 0 && MissingFromManifest.Count == 0;
            
            public string Summary => IsHealthy 
                ? $"✅ Saludable ({ValidFiles}/{TotalFiles} archivos verificados)" 
                : $"❌ Problemas detectados: {CorruptedFiles.Count} corruptos, {MissingFromManifest.Count} sin registrar.";
        }

        public static HealthReport VerifyThemeIntegrity(ThemeSettings config, GeneralSettings general)
        {
            var report = new HealthReport();
            if (!Directory.Exists(config.OutputKbFolder)) return report;

            string manifestPath = Path.Combine(config.OutputKbFolder, general.ChecksumsFile);
            var manifest = LoadManifest(manifestPath);

            var kbFiles = Directory.GetFiles(config.OutputKbFolder, "*.json")
                                   .Where(f => !f.EndsWith(general.ChecksumsFile))
                                   .ToList();

            report.TotalFiles = kbFiles.Count;

            foreach (var file in kbFiles)
            {
                string fileName = Path.GetFileName(file);
                if (manifest.Entries.TryGetValue(fileName, out var entry))
                {
                    string currentHash = Hashing.ComputeFileHash(file);
                    if (currentHash == entry.Checksum)
                    {
                        report.ValidFiles++;
                    }
                    else
                    {
                        report.CorruptedFiles.Add(fileName);
                    }
                }
                else
                {
                    report.MissingFromManifest.Add(fileName);
                }
            }

            return report;
        }

        public static void RepairThemeIntegrity(ThemeSettings config, AppSettings settings)
        {
            if (!Directory.Exists(config.OutputKbFolder)) return;

            var kbFiles = Directory.GetFiles(config.OutputKbFolder, "*.json")
                                   .Where(f => !f.EndsWith(settings.General.ChecksumsFile))
                                   .ToList();

            foreach (var file in kbFiles)
            {
                JsonExporter.UpdateChecksumsManifest(file, settings);
            }
        }

        private static ChecksumManifest LoadManifest(string path)
        {
            if (!File.Exists(path)) return new ChecksumManifest();
            try
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<ChecksumManifest>(json) ?? new();
            }
            catch { return new ChecksumManifest(); }
        }
    }
}
