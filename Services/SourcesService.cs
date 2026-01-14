using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class SourcesService
    {
        private readonly SqliteDataService _dataService;

        public SourcesService(SqliteDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<List<SourceItem>> GetAllSourcesAsync()
        {
            return await _dataService.GetSourcesAsync();
        }

        public async Task AddSourceAsync(SourceItem source)
        {
            await _dataService.AddSourceAsync(source);
        }

        public async Task ToggleSourceActiveAsync(SourceItem source)
        {
            source.IsActive = !source.IsActive;
            await _dataService.UpdateSourceAsync(source);
        }

        public async Task DeleteSourceAsync(SourceItem source)
        {
            await _dataService.DeleteSourceAsync(source.Id);
        }

        public async Task ExportToCsvAsync(string filePath)
        {
            var sources = await _dataService.GetSourcesAsync();
            var sb = new StringBuilder();
            sb.AppendLine("Name,Type,Value,IsActive");

            foreach (var s in sources)
            {
                sb.AppendLine($"{EscapeCsv(s.Name)},{s.Type},{EscapeCsv(s.Value)},{s.IsActive}");
            }

            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
        }

        public async Task ImportFromCsvAsync(string filePath)
        {
            if (!File.Exists(filePath)) return;

            var lines = await File.ReadAllLinesAsync(filePath);
            // Skip header
            foreach (var line in lines.Skip(1))
            {
                var parts = ParseCsvLine(line);
                if (parts.Length >= 4)
                {
                    var source = new SourceItem
                    {
                        Name = parts[0],
                        Type = parts[1],
                        Value = parts[2],
                        IsActive = bool.TryParse(parts[3], out bool active) && active,
                        LastChecked = DateTime.Now
                    };
                    await _dataService.AddSourceAsync(source);
                }
            }
        }

        public async Task<string> GenerateSelectionReportAsync()
        {
            var sources = await _dataService.GetSourcesAsync();
            var activeSources = sources.Where(s => s.IsActive).ToList();
            var contextFiles = await _dataService.GetAllContextFilesAsync();

            var sb = new StringBuilder();
            sb.AppendLine($"# REPORTE DE FUENTES ACTIVAS - {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine("--------------------------------------------------");
            sb.AppendLine($"Total Fuentes: {sources.Count} | Activas: {activeSources.Count}");
            sb.AppendLine();

            foreach (var source in activeSources)
            {
                sb.AppendLine($"## [{source.Type}] {source.Name}");
                sb.AppendLine($"   Ruta/URL: {source.Value}");
                
                if (source.Type == "Folder")
                {
                    var matchingFiles = contextFiles.Where(f => f.FilePath.StartsWith(source.Value, StringComparison.OrdinalIgnoreCase)).ToList();
                    sb.AppendLine($"   Archivos Procesados: {matchingFiles.Count}");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private string EscapeCsv(string field)
        {
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n"))
                return $"\"{field.Replace("\"", "\"\"")}\"";
            return field;
        }

        private string[] ParseCsvLine(string line)
        {
            // Simple CSV parser (assumes no complex nested quotes for this MVP)
            return line.Split(',');
        }
    }
}