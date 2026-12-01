using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class ExportEngine
    {
        private readonly string _exportFolder;

        public ExportEngine()
        {
            _exportFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Finanzas",
                "Exports"
            );
            Directory.CreateDirectory(_exportFolder);
        }

        public async Task<ExportResult> ExportToFolderAsync(string path, ExportFormat format, List<Transaction> transactions, string reason = "")
        {
            var exportPath = string.IsNullOrEmpty(path) ? _exportFolder : path;
            Directory.CreateDirectory(exportPath);

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var fileName = $"finanzas_export_{timestamp}";
            var metadata = CreateMetadata(transactions, format, exportPath, reason);

            string filePath;
            string content;
            byte[] dataBytes;

            switch (format)
            {
                case ExportFormat.Json:
                    filePath = Path.Combine(exportPath, $"{fileName}.json");
                    content = await ExportToJsonAsync(transactions, metadata);
                    dataBytes = Encoding.UTF8.GetBytes(content);
                    break;

                case ExportFormat.Csv:
                    filePath = Path.Combine(exportPath, $"{fileName}.csv");
                    content = await ExportToCsvAsync(transactions, metadata);
                    dataBytes = Encoding.UTF8.GetBytes(content);
                    break;

                case ExportFormat.Both:
                    var jsonResult = await ExportToFolderAsync(exportPath, ExportFormat.Json, transactions, reason);
                    var csvResult = await ExportToFolderAsync(exportPath, ExportFormat.Csv, transactions, reason);
                    return new ExportResult
                    {
                        Success = jsonResult.Success && csvResult.Success,
                        FilePath = jsonResult.FilePath,
                        Metadata = jsonResult.Metadata,
                        Message = $"JSON: {jsonResult.FilePath}\nCSV: {csvResult.FilePath}"
                    };

                default:
                    throw new ArgumentException($"Formato no soportado: {format}");
            }

            var integrityHash = ComputeSha3Hash(dataBytes);
            metadata.IntegrityHash = integrityHash;

            if (format == ExportFormat.Json)
            {
                var jsonWithMetadata = await AddMetadataToJsonAsync(content, metadata);
                await File.WriteAllTextAsync(filePath, jsonWithMetadata);
            }
            else
            {
                await File.WriteAllTextAsync(filePath, content);
                await WriteMetadataFileAsync(filePath, metadata);
            }

            return new ExportResult
            {
                Success = true,
                FilePath = filePath,
                Metadata = metadata,
                Message = $"Exportado correctamente a: {filePath}"
            };
        }

        public async Task<ExportResult> ExportTransactionsAsync(List<Transaction> transactions, string reason = "")
        {
            return await ExportToFolderAsync(_exportFolder, ExportFormat.Both, transactions, reason);
        }

        public async Task<ExportResult> ExportTransactionsJsonAsync(List<Transaction> transactions, string reason = "")
        {
            return await ExportToFolderAsync(_exportFolder, ExportFormat.Json, transactions, reason);
        }

        public async Task<ExportResult> ExportTransactionsCsvAsync(List<Transaction> transactions, string reason = "")
        {
            return await ExportToFolderAsync(_exportFolder, ExportFormat.Csv, transactions, reason);
        }

        private ExportMetadata CreateMetadata(List<Transaction> transactions, ExportFormat format, string sourcePath, string reason)
        {
            var orderedTransactions = transactions.OrderBy(t => t.Date).ToList();
            
            return new ExportMetadata
            {
                ExportDate = DateTime.Now,
                DataVersion = "1.0",
                RecordCount = transactions.Count,
                ExportFormat = format.ToString().ToLower(),
                SourcePath = sourcePath,
                DataStartDate = orderedTransactions.FirstOrDefault()?.Date,
                DataEndDate = orderedTransactions.LastOrDefault()?.Date,
                ExportReason = reason
            };
        }

        private string ComputeSha3Hash(byte[] data)
        {
            try
            {
                var method = typeof(HashAlgorithm).Assembly.GetType("System.Security.Cryptography.SHA3_256");
                if (method != null)
                {
                    using var sha3 = (HashAlgorithm)Activator.CreateInstance(method)!;
                    var hash = sha3.ComputeHash(data);
                    return Convert.ToHexString(hash).ToLowerInvariant();
                }
            }
            catch
            {
            }

            using var sha256 = SHA256.Create();
            var hash256 = sha256.ComputeHash(data);
            return Convert.ToHexString(hash256).ToLowerInvariant();
        }

        private async Task<string> ExportToJsonAsync(List<Transaction> transactions, ExportMetadata metadata)
        {
            var options = new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            return JsonSerializer.Serialize(new
            {
                metadata = new
                {
                    metadata.ExportDate,
                    metadata.DataVersion,
                    metadata.RecordCount,
                    metadata.ExportFormat,
                    metadata.SourcePath,
                    metadata.IntegrityHash,
                    metadata.DataStartDate,
                    metadata.DataEndDate,
                    metadata.ExportReason
                },
                transactions = transactions
            }, options);
        }

        private async Task<string> AddMetadataToJsonAsync(string content, ExportMetadata metadata)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var metadataJson = JsonSerializer.Serialize(new
            {
                metadata = new
                {
                    metadata.ExportDate,
                    metadata.DataVersion,
                    metadata.RecordCount,
                    metadata.ExportFormat,
                    metadata.SourcePath,
                    metadata.IntegrityHash,
                    metadata.DataStartDate,
                    metadata.DataEndDate,
                    metadata.ExportReason
                }
            }, options);
            
            var lastBraceIndex = content.LastIndexOf('}');
            if (lastBraceIndex > 0)
            {
                return content.Substring(0, lastBraceIndex) + ",\n  \"_exportMetadata\": " + 
                       metadataJson.Substring(metadataJson.IndexOf('{')) + "\n}";
            }
            
            return "{\n  \"_exportMetadata\": " + metadataJson + ",\n  \"transactions\": []\n}";
        }

        private async Task<string> ExportToCsvAsync(List<Transaction> transactions, ExportMetadata metadata)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("# FinanzasPersonales Export");
            sb.AppendLine($"# ExportDate: {metadata.ExportDate:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"# DataVersion: {metadata.DataVersion}");
            sb.AppendLine($"# RecordCount: {metadata.RecordCount}");
            sb.AppendLine($"# IntegrityHash: {metadata.IntegrityHash}");
            sb.AppendLine($"# DataStartDate: {metadata.DataStartDate:yyyy-MM-dd}");
            sb.AppendLine($"# DataEndDate: {metadata.DataEndDate:yyyy-MM-dd}");
            sb.AppendLine($"# Reason: {metadata.ExportReason}");
            sb.AppendLine();

            sb.AppendLine("Id,Amount,Category,SubCategory,Description,Date,IsIncome");

            foreach (var t in transactions)
            {
                var escapedDescription = t.Description.Replace("\"", "\"\"");
                sb.AppendLine($"{t.Id},{t.Amount},{t.Category},{t.SubCategory},\"{escapedDescription}\",{t.Date:yyyy-MM-dd},{t.IsIncome}");
            }

            return sb.ToString();
        }

        private async Task WriteMetadataFileAsync(string filePath, ExportMetadata metadata)
        {
            var metadataPath = filePath + ".meta.json";
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(metadata, options);
            await File.WriteAllTextAsync(metadataPath, json);
        }

        public bool VerifyIntegrity(string filePath)
        {
            if (!File.Exists(filePath))
                return false;

            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            
            try
            {
                if (extension == ".json")
                {
                    return VerifyJsonIntegrity(filePath);
                }
                else if (extension == ".csv")
                {
                    return VerifyCsvIntegrity(filePath);
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private bool VerifyJsonIntegrity(string filePath)
        {
            var content = File.ReadAllText(filePath);
            var dataBytes = Encoding.UTF8.GetBytes(content);
            var computedHash = ComputeSha3Hash(dataBytes);

            try
            {
                var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                
                if (root.TryGetProperty("_exportMetadata", out var meta))
                {
                    if (meta.TryGetProperty("integrityHash", out var storedHashElement))
                    {
                        var storedHash = storedHashElement.GetString();
                        return storedHash == computedHash;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private bool VerifyCsvIntegrity(string filePath)
        {
            var content = File.ReadAllText(filePath);
            var dataBytes = Encoding.UTF8.GetBytes(content);
            var computedHash = ComputeSha3Hash(dataBytes);
            var metaPath = filePath + ".meta.json";

            if (!File.Exists(metaPath))
                return false;

            try
            {
                var metaJson = File.ReadAllText(metaPath);
                var doc = JsonDocument.Parse(metaJson);
                var root = doc.RootElement;
                
                if (root.TryGetProperty("integrityHash", out var hashElement))
                {
                    var storedHash = hashElement.GetString();
                    return storedHash == computedHash;
                }
            }
            catch
            {
            }

            return false;
        }

        public List<ExportFileInfo> GetExportHistory()
        {
            var files = new List<ExportFileInfo>();
            
            if (!Directory.Exists(_exportFolder))
                return files;

            foreach (var file in Directory.GetFiles(_exportFolder, "*.*"))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".json" || ext == ".csv")
                {
                    files.Add(new ExportFileInfo
                    {
                        FilePath = file,
                        FileName = Path.GetFileName(file),
                        CreatedAt = File.GetCreationTime(file),
                        Size = new FileInfo(file).Length
                    });
                }
            }

            return files.OrderByDescending(f => f.CreatedAt).ToList();
        }
    }

    public enum ExportFormat
    {
        Json,
        Csv,
        Both
    }

    public class ExportResult
    {
        public bool Success { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public ExportMetadata Metadata { get; set; } = new();
        public string Message { get; set; } = string.Empty;
    }

    public class ExportFileInfo
    {
        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public long Size { get; set; }
    }
}
