using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class BackupService
    {
        private readonly string _backupFolder;
        private readonly int _maxBackupCount = 10;

        public BackupService()
        {
            var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _backupFolder = Path.Combine(appDataFolder, "FinanzasPersonal", "backups");
            Directory.CreateDirectory(_backupFolder);
        }

        public async Task<BackupResult> CreateBackupAsync(List<Transaction> transactions)
        {
            var result = new BackupResult();

            try
            {
                var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                var backupFileName = $"backup_{timestamp}.json";
                var backupFilePath = Path.Combine(_backupFolder, backupFileName);

                var backupData = new BackupData
                {
                    CreatedAt = DateTime.UtcNow,
                    Timestamp = timestamp,
                    TransactionCount = transactions.Count,
                    TotalAmount = 0
                };

                backupData.Transactions = transactions;

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                var json = JsonSerializer.Serialize(backupData, options);
                await File.WriteAllTextAsync(backupFilePath, json);

                result.IsSuccess = true;
                result.BackupFilePath = backupFilePath;
                result.BackupTimestamp = timestamp;

                CleanupOldBackups();

                result.Message = $"Respaldo creado exitosamente: {backupFileName}";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error al crear respaldo: {ex.Message}";
            }

            return result;
        }

        public async Task<RestoreResult> RestoreFromBackupAsync(string backupFilePath)
        {
            var result = new RestoreResult();

            try
            {
                if (!File.Exists(backupFilePath))
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = $"El archivo de respaldo no existe: {backupFilePath}";
                    return result;
                }

                var json = await File.ReadAllTextAsync(backupFilePath);
                var backupData = JsonSerializer.Deserialize<BackupData>(json);

                if (backupData == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "No se pudo deserializar el respaldo.";
                    return result;
                }

                result.RestoredTransactions = backupData.Transactions;
                result.TransactionCount = backupData.TransactionCount;
                result.BackupTimestamp = backupData.Timestamp;
                result.IsSuccess = true;
                result.Message = $"Restauración exitosa. {backupData.TransactionCount} transacciones restauradas.";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error al restaurar respaldo: {ex.Message}";
            }

            return result;
        }

        public List<BackupInfo> GetAvailableBackups()
        {
            var backups = new List<BackupInfo>();

            if (!Directory.Exists(_backupFolder))
                return backups;

            var backupFiles = Directory.GetFiles(_backupFolder, "backup_*.json")
                .OrderByDescending(f => File.GetCreationTimeUtc(f))
                .ToList();

            foreach (var filePath in backupFiles)
            {
                try
                {
                    var json = File.ReadAllText(filePath);
                    var backupData = JsonSerializer.Deserialize<BackupData>(json);

                    backups.Add(new BackupInfo
                    {
                        FilePath = filePath,
                        Timestamp = backupData?.Timestamp ?? Path.GetFileNameWithoutExtension(filePath),
                        CreatedAt = backupData?.CreatedAt ?? File.GetCreationTimeUtc(filePath),
                        TransactionCount = backupData?.TransactionCount ?? 0
                    });
                }
                catch
                {
                    backups.Add(new BackupInfo
                    {
                        FilePath = filePath,
                        Timestamp = Path.GetFileNameWithoutExtension(filePath),
                        CreatedAt = File.GetCreationTimeUtc(filePath),
                        TransactionCount = 0
                    });
                }
            }

            return backups;
        }

        private void CleanupOldBackups()
        {
            try
            {
                var backupFiles = Directory.GetFiles(_backupFolder, "backup_*.json")
                    .OrderByDescending(f => File.GetCreationTimeUtc(f))
                    .Skip(_maxBackupCount)
                    .ToList();

                foreach (var file in backupFiles)
                {
                    File.Delete(file);
                }
            }
            catch
            {
            }
        }
    }

    public class BackupData
    {
        public DateTime CreatedAt { get; set; }
        public string Timestamp { get; set; } = string.Empty;
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<Transaction> Transactions { get; set; } = new();
    }

    public class BackupResult
    {
        public bool IsSuccess { get; set; }
        public string? BackupFilePath { get; set; }
        public string? BackupTimestamp { get; set; }
        public string? Message { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class RestoreResult
    {
        public bool IsSuccess { get; set; }
        public List<Transaction> RestoredTransactions { get; set; } = new();
        public int TransactionCount { get; set; }
        public string? BackupTimestamp { get; set; }
        public string? Message { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class BackupInfo
    {
        public string FilePath { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int TransactionCount { get; set; }
    }
}