using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly IExcelImporter _excelImporter;
        private readonly IDuplicateDetectionService _duplicateDetectionService;
        private readonly IFinancialEngine _financialEngine;
        private readonly BackupService _backupService;
        private readonly SystemMonitorService _systemMonitor;
        private readonly string _dataFilePath;

        public TransactionService(
            IExcelImporter excelImporter,
            IDuplicateDetectionService duplicateDetectionService,
            IFinancialEngine financialEngine)
        {
            var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dataFolder = Path.Combine(appDataFolder, "FinanzasPersonal", "data");
            Directory.CreateDirectory(dataFolder);
            _dataFilePath = Path.Combine(dataFolder, "transactions.json");

            _excelImporter = excelImporter;
            _duplicateDetectionService = duplicateDetectionService;
            _financialEngine = financialEngine;
            _backupService = new BackupService();
            _systemMonitor = new SystemMonitorService();
        }

        public async Task<TransactionOperationResult> AddTransactionAsync(Transaction transaction)
        {
            var result = new TransactionOperationResult();

            try
            {
                if (transaction.Amount < 0)
                {
                    throw new InvalidAmountException(transaction.Amount);
                }

                var existingTransactions = await LoadTransactionsAsync();
                var hash = _duplicateDetectionService.CalculateTransactionHash(transaction);

                if (_duplicateDetectionService.IsDuplicate(transaction, existingTransactions))
                {
                    result.IsSuccess = false;
                    result.Message = "Transacción duplicada detectada.";
                    result.ErrorCode = "DUPLICATE_TRANSACTION";
                    return result;
                }

                transaction.TransactionHash = hash;
                transaction.CreatedAt = DateTime.UtcNow;

                existingTransactions.Add(transaction);
                await SaveTransactionsAsync(existingTransactions);

                _systemMonitor.LogInfo("TransactionService", "Transacción agregada",
                    new Dictionary<string, object>
                    {
                        ["TransactionId"] = transaction.Id,
                        ["Amount"] = transaction.Amount,
                        ["Type"] = transaction.Type.ToString(),
                        ["Category"] = transaction.Category ?? "N/A"
                    });

                result.IsSuccess = true;
                result.Transaction = transaction;
                result.Message = "Transacción agregada exitosamente.";
            }
            catch (InvalidAmountException ex)
            {
                result.IsSuccess = false;
                result.Message = ex.Message;
                result.ErrorCode = "INVALID_AMOUNT";
                result.Exception = ex;
                _systemMonitor.LogError("TransactionService", "Monto inválido", ex);
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = "Error al agregar transacción.";
                result.ErrorCode = "UNKNOWN_ERROR";
                result.Exception = ex;
                _systemMonitor.LogError("TransactionService", "Error al agregar transacción", ex);
            }

            return result;
        }

        public async Task<ImportOperationResult> ImportTransactionsAsync(string filePath)
        {
            var result = new ImportOperationResult();

            try
            {
                _systemMonitor.LogInfo("TransactionService", $"Iniciando importación desde {filePath}");

                var existingTransactions = await LoadTransactionsAsync();

                var backupResult = await _backupService.CreateBackupAsync(existingTransactions);
                if (backupResult.IsSuccess)
                {
                    _systemMonitor.LogInfo("TransactionService", $"Respaldo creado: {backupResult.BackupTimestamp}");
                }

                var importResult = await _excelImporter.ImportFromExcelAsync(filePath);
                if (!importResult.IsSuccess)
                {
                    result.IsSuccess = false;
                    result.Message = importResult.ErrorMessage;
                    result.ErrorCode = "IMPORT_ERROR";
                    return result;
                }

                var duplicateResult = _duplicateDetectionService.DetectDuplicates(
                    importResult.ImportedTransactions,
                    existingTransactions
                );

                var validTransactions = duplicateResult.UniqueTransactions;
                foreach (var transaction in validTransactions)
                {
                    transaction.TransactionHash = _duplicateDetectionService.CalculateTransactionHash(transaction);
                    transaction.CreatedAt = DateTime.UtcNow;
                }

                existingTransactions.AddRange(validTransactions);
                await SaveTransactionsAsync(existingTransactions);

                var summary = _financialEngine.GenerateFinancialSummary(existingTransactions);

                result.IsSuccess = true;
                result.ImportedCount = duplicateResult.UniqueCount;
                result.DuplicateCount = duplicateResult.DuplicateCount;
                result.InvalidRows = importResult.InvalidRows;
                result.CultureUsed = importResult.CultureUsed;
                result.TotalTransactions = existingTransactions.Count;
                result.FinancialSummary = summary;
                result.Message = $"Importación completada. {duplicateResult.UniqueCount} transacciones agregadas, {duplicateResult.DuplicateCount} duplicados omitidos.";

                _systemMonitor.LogInfo("TransactionService", $"Importación completada",
                    new Dictionary<string, object>
                    {
                        ["Imported"] = duplicateResult.UniqueCount,
                        ["Duplicates"] = duplicateResult.DuplicateCount,
                        ["Culture"] = importResult.CultureUsed
                    });
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = "Error crítico durante la importación.";
                result.ErrorCode = "CRITICAL_ERROR";
                result.Exception = ex;
                _systemMonitor.LogError("TransactionService", "Error crítico en importación", ex);
            }

            return result;
        }

        public async Task<List<Transaction>> LoadTransactionsAsync()
        {
            try
            {
                if (!File.Exists(_dataFilePath))
                    return new List<Transaction>();

                var json = await File.ReadAllTextAsync(_dataFilePath);
                if (string.IsNullOrWhiteSpace(json))
                    return new List<Transaction>();

                var options = new JsonSerializerOptions();
                var transactions = JsonSerializer.Deserialize<List<Transaction>>(json, options);
                return transactions ?? new List<Transaction>();
            }
            catch
            {
                return new List<Transaction>();
            }
        }

        public async Task<List<Transaction>> GetAllTransactionsAsync()
        {
            return await LoadTransactionsAsync();
        }

        public async Task<bool> SaveTransactionsAsync(List<Transaction> transactions)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(transactions, options);
                await File.WriteAllTextAsync(_dataFilePath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public FinancialSummary GetFinancialSummary()
        {
            var transactions = LoadTransactionsAsync().Result;
            return _financialEngine.GenerateFinancialSummary(transactions);
        }

        public List<Transaction> GetTransactionsByDateRange(DateTime startDate, DateTime endDate)
        {
            var transactions = LoadTransactionsAsync().Result;
            return transactions
                .Where(t => t.Date >= startDate && t.Date <= endDate)
                .OrderByDescending(t => t.Date)
                .ToList();
        }

        public List<Transaction> GetTransactionsByCategory(string category)
        {
            var transactions = LoadTransactionsAsync().Result;
            return transactions
                .Where(t => t.Category == category)
                .OrderByDescending(t => t.Date)
                .ToList();
        }

        public async Task<TransactionOperationResult> UpdateTransactionAsync(int transactionId, Transaction updatedTransaction)
        {
            var result = new TransactionOperationResult();

            try
            {
                var transactions = await LoadTransactionsAsync();
                var existingTransaction = transactions.FirstOrDefault(t => t.Id == transactionId);

                if (existingTransaction == null)
                {
                    result.IsSuccess = false;
                    result.Message = "Transacción no encontrada.";
                    result.ErrorCode = "NOT_FOUND";
                    return result;
                }

                if (updatedTransaction.Amount < 0)
                {
                    throw new InvalidAmountException(updatedTransaction.Amount);
                }

                existingTransaction.Date = updatedTransaction.Date;
                existingTransaction.Amount = updatedTransaction.Amount;
                existingTransaction.Description = updatedTransaction.Description;
                existingTransaction.Category = updatedTransaction.Category;
                existingTransaction.SubCategory = updatedTransaction.SubCategory;
                existingTransaction.IsIncome = updatedTransaction.IsIncome;
                existingTransaction.IsTransfer = updatedTransaction.IsTransfer;
                existingTransaction.TransactionHash = _duplicateDetectionService.CalculateTransactionHash(existingTransaction);

                await SaveTransactionsAsync(transactions);

                result.IsSuccess = true;
                result.Transaction = existingTransaction;
                result.Message = "Transacción actualizada exitosamente.";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = "Error al actualizar transacción.";
                result.Exception = ex;
                _systemMonitor.LogError("TransactionService", "Error al actualizar transacción", ex);
            }

            return result;
        }

        public async Task<TransactionOperationResult> DeleteTransactionAsync(int transactionId)
        {
            var result = new TransactionOperationResult();

            try
            {
                var transactions = await LoadTransactionsAsync();
                var transactionToRemove = transactions.FirstOrDefault(t => t.Id == transactionId);

                if (transactionToRemove == null)
                {
                    result.IsSuccess = false;
                    result.Message = "Transacción no encontrada.";
                    result.ErrorCode = "NOT_FOUND";
                    return result;
                }

                transactions.Remove(transactionToRemove);
                await SaveTransactionsAsync(transactions);

                result.IsSuccess = true;
                result.Message = "Transacción eliminada exitosamente.";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = "Error al eliminar transacción.";
                result.Exception = ex;
                _systemMonitor.LogError("TransactionService", "Error al eliminar transacción", ex);
            }

            return result;
        }
    }

    public class TransactionOperationResult
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }
        public Transaction? Transaction { get; set; }
        public Exception? Exception { get; set; }
    }

    public class ImportOperationResult
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }
        public int ImportedCount { get; set; }
        public int DuplicateCount { get; set; }
        public int InvalidRows { get; set; }
        public string? CultureUsed { get; set; }
        public int TotalTransactions { get; set; }
        public FinancialSummary? FinancialSummary { get; set; }
        public Exception? Exception { get; set; }
    }
}