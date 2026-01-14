using GemKBHarvester.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GemKBHarvester.Services
{
    public static class ImportExportService
    {
        public static void ExportToCsv(IEnumerable<KbEntry> entries, string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("KbId,Domain,Subdomain,Level,Content,SourceHash,CreatedAt,Checksum");
            foreach (var entry in entries)
            {
                var contentEscaped = entry.Content.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
                sb.AppendLine($"{entry.KbId},{entry.Domain},{entry.Subdomain},{entry.Level},\"{contentEscaped}\",{entry.SourceHash},{entry.CreatedAt:O},{entry.Checksum}");
            }
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        public static void ExportToCombinedJson(IEnumerable<KbEntry> entries, string filePath)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(entries, options);
            File.WriteAllText(filePath, json, Encoding.UTF8);
        }

        public static List<KbEntry> LoadAllFromTheme(string themeFolder)
        {
            var entries = new List<KbEntry>();
            if (!Directory.Exists(themeFolder)) return entries;

            var files = Directory.GetFiles(themeFolder, "*.json")
                                 .Where(f => !f.EndsWith("checksums.json"));

            foreach (var file in files)
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var entry = JsonSerializer.Deserialize<KbEntry>(json);
                    if (entry != null) entries.Add(entry);
                }
                catch { /* Ignore corrupted files during export */ }
            }
            return entries;
        }

        public static void ImportFromJson(string filePath, string targetFolder, AppSettings settings)
        {
            string json = File.ReadAllText(filePath);
            var entries = JsonSerializer.Deserialize<List<KbEntry>>(json);
            if (entries == null) return;

            foreach (var entry in entries)
            {
                JsonExporter.SaveKbEntry(entry, targetFolder);
                string kbFile = Path.Combine(targetFolder, $"{entry.Domain}_{entry.CreatedAt:yyyyMMdd}_{entry.Checksum[..8]}.json");
                JsonExporter.UpdateChecksumsManifest(kbFile, settings);
            }
        }
    }
}
