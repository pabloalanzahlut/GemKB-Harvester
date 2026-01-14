using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using GemKBHarvester.Models;
using GemKBHarvester.Utils;

namespace GemKBHarvester.Services
{
    public static class JsonExporter
    {
        private static readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static string SaveKbEntry(KbEntry entry, string outputFolder)
        {
            // Crear carpeta si no existe
            Directory.CreateDirectory(outputFolder);

            // Nombre del archivo: {dominio}_{fecha}_{primeros8_checksum}.json
            string fileName = $"{entry.Domain}_{entry.CreatedAt:yyyyMMdd}_{entry.Checksum[..8]}.json";
            string fullPath = Path.Combine(outputFolder, fileName);

            // Escribir JSON
            string json = JsonSerializer.Serialize(entry, _options);
            File.WriteAllText(fullPath, json, System.Text.Encoding.UTF8);

            return fullPath;
        }

        public static void UpdateChecksumsManifest(string kbFilePath, AppSettings settings)
        {
            string manifestPath = Path.Combine(
                Path.GetDirectoryName(kbFilePath)!,
                settings.General.ChecksumsFile
            );

            var manifest = new ChecksumManifest();
            if (File.Exists(manifestPath))
            {
                string manifestJson = File.ReadAllText(manifestPath);
                manifest = JsonSerializer.Deserialize<ChecksumManifest>(manifestJson) ?? new();
            }

            string fileHash = Hashing.ComputeFileHash(kbFilePath);
            string fileName = Path.GetFileName(kbFilePath);

            manifest.Entries[fileName] = new ChecksumEntry
            {
                FilePath = kbFilePath,
                Checksum = fileHash,
                LastModified = DateTime.UtcNow,
                LastVerified = DateTime.UtcNow
            };

            string updatedJson = JsonSerializer.Serialize(manifest, _options);
            File.WriteAllText(manifestPath, updatedJson, System.Text.Encoding.UTF8);
        }
    }
}