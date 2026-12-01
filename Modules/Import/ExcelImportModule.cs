using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.Modules.Import
{
    public class ExcelImportModule : ModuleBase
    {
        private readonly ExcelService _excelService;

        private int _totalImports = 0;
        private int _successfulImports = 0;
        private int _failedImports = 0;
        private DateTime _lastImportTime = DateTime.MinValue;

        public int TotalImports => _totalImports;
        public int SuccessfulImports => _successfulImports;
        public int FailedImports => _failedImports;
        public DateTime LastImportTime => _lastImportTime;

        public double SuccessRate => _totalImports > 0
            ? (double)_successfulImports / _totalImports * 100
            : 0;

        public ExcelImportModule()
        {
            ModuleName = "ExcelImportModule";
            ModuleVersion = "1.0.0";
            IsCritical = false;
            _excelService = new ExcelService();
        }

        public override async Task InitializeAsync()
        {
            State = ModuleState.Initializing;
            ModuleLogger.Log(ModuleName, "Initializing Excel import module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(() =>
                {
                    ValidateDependencies();
                    ModuleLogger.Log(ModuleName, "Excel service validated successfully", LogLevel.Debug);
                }, "ExcelImportModule.InitializeAsync");

                State = ModuleState.Running;
                ModuleLogger.Log(ModuleName, "Excel import module initialized successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to initialize ExcelImportModule", true);
                State = ModuleState.Error;
            }
        }

        public override async Task ShutdownAsync()
        {
            ModuleLogger.Log(ModuleName, "Shutting down Excel import module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(() =>
                {
                    ModuleLogger.Log(ModuleName,
                        $"Import statistics: Total={_totalImports}, Success={_successfulImports}, Failed={_failedImports}",
                        LogLevel.Info);
                }, "ExcelImportModule.ShutdownAsync");

                State = ModuleState.Stopped;
                ModuleLogger.Log(ModuleName, "Excel import module shut down successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                HandleError(ex, "Error during shutdown", true);
            }
        }

        public override async Task<ModuleHealthResult> GetHealthAsync()
        {
            var result = new ModuleHealthResult
            {
                LastChecked = DateTime.Now
            };

            try
            {
                await ExecuteSafelyAsync(() =>
                {
                    var isHealthy = SuccessRate >= 80;
                    result.IsHealthy = isHealthy;
                    result.Message = isHealthy
                        ? $"Healthy: Success rate {SuccessRate:F1}% ({_successfulImports}/{_totalImports})"
                        : $"Warning: Low success rate {SuccessRate:F1}% ({_successfulImports}/{_totalImports})";
                    result.AdditionalInfo = $"Last import: {_lastImportTime:yyyy-MM-dd HH:mm}";
                }, "ExcelImportModule.GetHealthAsync");
            }
            catch (Exception ex)
            {
                HandleError(ex, "Health check failed", true);
                result.IsHealthy = false;
                result.Message = $"Health check failed: {ex.Message}";
            }

            return result;
        }

        public async Task<ImportResult> ImportFromFileAsync(string filePath)
        {
            ModuleLogger.Log(ModuleName, $"Starting import from: {filePath}", LogLevel.Info);

            var result = new ImportResult
            {
                SourceFile = filePath,
                StartTime = DateTime.Now
            };

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    await ValidateFileAsync(filePath);
                    
                    await CreatePreImportBackupAsync();
                    
                    result.ImportedTransactions = await _excelService.ImportTransactionsAsync(filePath);

                    _totalImports++;
                    _successfulImports++;
                    _lastImportTime = DateTime.Now;

                    result.Success = true;
                    result.EndTime = DateTime.Now;
                    result.Message = $"Successfully imported {result.ImportedTransactions.Count()} transactions";

                    ModuleLogger.Log(ModuleName, result.Message, LogLevel.Info);
                }, "ExcelImportModule.ImportFromFileAsync");
            }
            catch (Exception ex)
            {
                _totalImports++;
                _failedImports++;

                result.Success = false;
                result.EndTime = DateTime.Now;
                result.ErrorMessage = ex.Message;
                result.ErrorType = ex.GetType().Name;
                result.StackTrace = ex.StackTrace ?? "";

                HandleError(ex, $"Failed to import from: {filePath}", true);
            }

            return result;
        }

        public async Task<ImportResult> ImportWithDeduplicationAsync(
            string filePath,
            List<Transaction> existingTransactions)
        {
            ModuleLogger.Log(ModuleName, $"Starting import with deduplication from: {filePath}", LogLevel.Info);

            var result = new ImportResult
            {
                SourceFile = filePath,
                StartTime = DateTime.Now
            };

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    await ValidateFileAsync(filePath);
                    
                    await CreatePreImportBackupAsync();
                    
                    var importedTransactions = await _excelService.ImportTransactionsAsync(filePath);

                    var existingSet = new HashSet<string>(
                        existingTransactions.Where(t => !string.IsNullOrEmpty(t.TransactionHash))
                        .Select(t => t.TransactionHash));

                    var uniqueNewTransactions = importedTransactions
                        .Where(tx => !string.IsNullOrEmpty(tx.TransactionHash) && 
                                    !existingSet.Contains(tx.TransactionHash))
                        .ToList();

                    result.ImportedTransactions = uniqueNewTransactions;
                    result.DuplicatesSkipped = importedTransactions.Count - uniqueNewTransactions.Count;

                    _totalImports++;
                    _successfulImports++;
                    _lastImportTime = DateTime.Now;

                    result.Success = true;
                    result.EndTime = DateTime.Now;

                    result.Message = $"Imported {uniqueNewTransactions.Count} unique transactions, skipped {result.DuplicatesSkipped} duplicates";
                    ModuleLogger.Log(ModuleName, result.Message, LogLevel.Info);
                }, "ExcelImportModule.ImportWithDeduplicationAsync");
            }
            catch (Exception ex)
            {
                _totalImports++;
                _failedImports++;

                result.Success = false;
                result.EndTime = DateTime.Now;
                result.ErrorMessage = ex.Message;
                result.ErrorType = ex.GetType().Name;
                result.StackTrace = ex.StackTrace ?? "";

                HandleError(ex, $"Failed to import from: {filePath}", true);
            }

            return result;
        }

        public async Task<ImportResult> ImportWithDeduplicationAsync(
            string filePath,
            List<Transaction> existingTransactions)
        {
            ModuleLogger.Log(ModuleName, $"Starting import with deduplication from: {filePath}", LogLevel.Info);

            var result = new ImportResult
            {
                SourceFile = filePath,
                StartTime = DateTime.Now
            };

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    await ValidateFileAsync(filePath);
                    var importedTransactions = await _excelService.ImportTransactionsAsync(filePath);

                    var existingSet = new HashSet<string>(
                        existingTransactions.Select(t => $"{t.Date:yyyy-MM-dd}-{t.Description}-{t.Amount}"));

                    var uniqueNewTransactions = importedTransactions
                        .Where(tx => !existingSet.Contains($"{tx.Date:yyyy-MM-dd}-{tx.Description}-{tx.Amount}"))
                        .ToList();

                    result.ImportedTransactions = uniqueNewTransactions;
                    result.DuplicatesSkipped = importedTransactions.Count - uniqueNewTransactions.Count;

                    _totalImports++;
                    _successfulImports++;
                    _lastImportTime = DateTime.Now;

                    result.Success = true;
                    result.EndTime = DateTime.Now;

                    result.Message = $"Imported {uniqueNewTransactions.Count} unique transactions, skipped {result.DuplicatesSkipped} duplicates";
                    ModuleLogger.Log(ModuleName, result.Message, LogLevel.Info);
                }, "ExcelImportModule.ImportWithDeduplicationAsync");
            }
            catch (Exception ex)
            {
                _totalImports++;
                _failedImports++;

                result.Success = false;
                result.EndTime = DateTime.Now;
                result.ErrorMessage = ex.Message;
                result.ErrorType = ex.GetType().Name;
                result.StackTrace = ex.StackTrace ?? "";

                HandleError(ex, $"Failed to import from: {filePath}", true);
            }

            return result;
        }

        public void ResetStatistics()
        {
            ModuleLogger.Log(ModuleName, "Resetting import statistics", LogLevel.Info);
            _totalImports = 0;
            _successfulImports = 0;
            _failedImports = 0;
        }

        private void ValidateDependencies()
        {
            ModuleLogger.Log(ModuleName, "Validating dependencies...", LogLevel.Debug);

            if (_excelService == null)
            {
                throw new InvalidOperationException("ExcelService dependency not available");
            }
        }

        private async Task CreatePreImportBackupAsync()
        {
            try
            {
                var backupDir = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "backups",
                    "pre-import");

                if (!System.IO.Directory.Exists(backupDir))
                {
                    System.IO.Directory.CreateDirectory(backupDir);
                }

                var backupFile = System.IO.Path.Combine(
                    backupDir,
                    $"backup_pre_import_{DateTime.Now:yyyyMMdd_HHmmss}.json");

                var dataFile = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "data",
                    "transactions.json");

                if (System.IO.File.Exists(dataFile))
                {
                    var data = await System.IO.File.ReadAllTextAsync(dataFile);
                    await System.IO.File.WriteAllTextAsync(backupFile, data);

                    ModuleLogger.Log(ModuleName, 
                        $"Pre-import backup created: {System.IO.Path.GetFileName(backupFile)}", 
                        LogLevel.Info);
                }
                else
                {
                    ModuleLogger.Log(ModuleName, 
                        "No existing data file found, skipping backup", 
                        LogLevel.Debug);
                }
            }
            catch (Exception ex)
            {
                ModuleLogger.Log(ModuleName, 
                    $"Pre-import backup failed: {ex.Message}", 
                    LogLevel.Warning);
            }
        }

        private async Task ValidateFileAsync(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty");
            }

            if (!System.IO.File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }

            var extension = System.IO.Path.GetExtension(filePath).ToLower();
            if (extension != ".xlsx" && extension != ".xls")
            {
                throw new NotSupportedException($"Unsupported file format: {extension}. Only .xlsx and .xls are supported.");
            }

            ModuleLogger.Log(ModuleName, $"File validation passed: {System.IO.Path.GetFileName(filePath)}", LogLevel.Debug);
        }
    }

    public class ImportResult
    {
        public string SourceFile { get; set; } = "";
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string ErrorMessage { get; set; } = "";
        public string ErrorType { get; set; } = "";
        public string StackTrace { get; set; } = "";
        public IEnumerable<Transaction>? ImportedTransactions { get; set; }
        public int DuplicatesSkipped { get; set; }

        public TimeSpan Duration => EndTime - StartTime;
        public int ImportedCount => ImportedTransactions?.Count() ?? 0;
    }
}
