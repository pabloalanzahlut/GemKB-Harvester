using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;
using Serilog;

namespace FinanzasPersonal.Services
{
    public class CsvImportService : ICsvImportService
    {
        private static readonly CultureInfo SpanishCulture = CultureInfo.CreateSpecificCulture("es-ES");
        private static readonly ILogger<CsvImportService> Logger;
        private readonly SqliteDataService _dataService;
        private readonly string _backupFolder;

        static CsvImportService()
        {
            Logger = LoggerFactory.Create(builder =>
            {
                builder.AddSerilog();
            }).CreateLogger<CsvImportService>();
        }

        public CsvImportService(SqliteDataService dataService = null)
        {
            _dataService = dataService;
            if (_dataService != null)
            {
                _backupFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backups");
                Directory.CreateDirectory(_backupFolder);
            }
        }

        public async Task<(List<Transaction> Transactions, List<string> Duplicates, string BackupPath)> ImportTransactionsWithBackupAsync(string filePath)
        {
            var transactions = new List<Transaction>();
            var duplicates = new List<string>();
            string backupPath = null;

            if (!File.Exists(filePath)) return (transactions, duplicates, backupPath);

            await CreateBackupBeforeImportAsync();

            transactions = await ImportTransactionsAsync(filePath);
            duplicates = await DetectDuplicatesAsync(transactions);

            return (transactions, duplicates, backupPath);
        }

        private async Task CreateBackupBeforeImportAsync()
        {
            if (_dataService == null) return;

            try
            {
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                backupPath = Path.Combine(_backupFolder, $"backup_pre_import_{timestamp}.db");
                _dataService.BackupDatabase(backupPath);
                Logger.Information("Respaldo automático creado: {BackupPath}", backupPath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error al crear respaldo automático antes de importar");
            }
        }

        private async Task<List<string>> DetectDuplicatesAsync(List<Transaction> newTransactions)
        {
            var duplicates = new List<string>();
            if (_dataService == null) return duplicates;

            try
            {
                var existingTransactions = await _dataService.GetAllTransactionsAsync();
                var existingHashes = new HashSet<string>(existingTransactions.Select(t => CalculateTransactionHash(t)));

                foreach (var transaction in newTransactions)
                {
                    var hash = CalculateTransactionHash(transaction);
                    if (existingHashes.Contains(hash))
                    {
                        duplicates.Add($"{transaction.Date:yyyy-MM-dd} - {transaction.Description} - €{transaction.Amount}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error al detectar duplicados");
            }

            return duplicates;
        }

        private static string CalculateTransactionHash(Transaction t)
        {
            var content = $"{t.Date:yyyy-MM-dd}|{t.Amount}|{t.Description}|{t.Category}";
            using var md5 = System.Security.Cryptography.MD5.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            var hash = md5.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }

        public async Task<List<Transaction>> ImportTransactionsAsync(string filePath)
        {
            var transactions = new List<Transaction>();
            if (!File.Exists(filePath)) return transactions;

            var lines = await File.ReadAllLinesAsync(filePath);
            if (lines.Length < 2) return transactions;

            var headerLine = lines[0];
            var headers = SplitCsvLine(headerLine).Select(h => h.ToLower().Trim()).ToArray();

            int dateIdx = Array.FindIndex(headers, h => h.Contains("date") || h.Contains("fecha"));
            int descIdx = Array.FindIndex(headers, h => h.Contains("description") || h.Contains("descripción") || h.Contains("concepto"));
            int amountIdx = Array.FindIndex(headers, h => h.Contains("amount") || h.Contains("monto") || h.Contains("importe"));
            int categoryIdx = Array.FindIndex(headers, h => h.Contains("category") || h.Contains("categoría"));

            if (dateIdx == -1) dateIdx = 0;
            if (descIdx == -1) descIdx = 1;
            if (amountIdx == -1) amountIdx = 2;

            int row = 1;
            foreach (var line in lines.Skip(1))
            {
                row++;
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = SplitCsvLine(line);

                if (parts.Length <= Math.Max(dateIdx, Math.Max(descIdx, amountIdx))) continue;

                if (DateTime.TryParse(parts[dateIdx], CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) ||
                    DateTime.TryParse(parts[dateIdx], CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                {
                    var desc = parts[descIdx].Trim();
                    var amountStr = parts[amountIdx].Replace("\"", "").Replace("€", "").Replace("$", "").Trim();

                    if (decimal.TryParse(amountStr, NumberStyles.Any, SpanishCulture, out var amount))
                    {
                        var category = (categoryIdx != -1 && parts.Length > categoryIdx) ? parts[categoryIdx] : "Sin Categoría";

                        transactions.Add(new Transaction
                        {
                            Date = date,
                            Description = desc,
                            Category = category,
                            Amount = Math.Abs(amount),
                            IsIncome = amount > 0
                        });
                    }
                    else
                    {
                        Logger.Warning("Fila {Row}: valor inválido '{Value}' ignorado", row, parts[amountIdx]);
                    }
                }
            }

            return transactions;
        }

        private string[] SplitCsvLine(string line)
        {
            // Simple CSV split handling quotes
            // Nota: Para producción crítica usar librería CsvHelper, esto es una implementación ligera
            var result = new List<string>();
            bool inQuotes = false;
            string current = "";

            foreach (char c in line)
            {
                if (c == '\"') inQuotes = !inQuotes;
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current);
                    current = "";
                }
                else current += c;
            }
            result.Add(current);
            return result.ToArray();
        }
    }
}