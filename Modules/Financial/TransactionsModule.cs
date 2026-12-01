using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.Modules.Financial
{
    public class TransactionsModule : ModuleBase
    {
        private readonly TransactionPersistence _transactionPersistence;
        private readonly object _dataLock = new();

        private List<Transaction>? _cachedTransactions;
        private DateTime _lastCacheTime = DateTime.MinValue;
        private readonly TimeSpan _cacheDuration = TimeSpan.FromSeconds(30);

        public List<Transaction>? CachedTransactions
        {
            get
            {
                lock (_dataLock)
                {
                    if (_cachedTransactions != null &&
                        DateTime.Now - _lastCacheTime < _cacheDuration)
                    {
                        return _cachedTransactions.ToList();
                    }
                    return null;
                }
            }
        }

        public TransactionsModule()
        {
            ModuleName = "TransactionsModule";
            ModuleVersion = "1.0.0";
            IsCritical = true;
            _transactionPersistence = new TransactionPersistence();
        }

        public override async Task InitializeAsync()
        {
            State = ModuleState.Initializing;
            ModuleLogger.Log(ModuleName, "Initializing transaction module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    await ValidateDataStoreAsync();
                    await LoadInitialDataAsync();
                }, "TransactionsModule.InitializeAsync");

                State = ModuleState.Running;
                ModuleLogger.Log(ModuleName, "Transactions module initialized successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to initialize TransactionsModule", false);
                State = ModuleState.Error;
                throw;
            }
        }

        public override async Task ShutdownAsync()
        {
            ModuleLogger.Log(ModuleName, "Shutting down transactions module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    lock (_dataLock)
                    {
                        _cachedTransactions = null;
                    }
                    await SavePendingChangesAsync();
                }, "TransactionsModule.ShutdownAsync");

                State = ModuleState.Stopped;
                ModuleLogger.Log(ModuleName, "Transactions module shut down successfully", LogLevel.Info);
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
                await ExecuteSafelyAsync(async () =>
                {
                    var transactions = await LoadTransactionsAsync();
                    var hasData = transactions != null && transactions.Count > 0;
                    var lastTransaction = hasData ?
                        transactions.OrderByDescending(t => t.Date).FirstOrDefault() : null;

                    result.IsHealthy = hasData;
                    result.Message = hasData
                        ? $"Healthy: {transactions.Count} transactions loaded"
                        : "Warning: No transactions found";
                    result.AdditionalInfo = lastTransaction != null
                        ? $"Last transaction: {lastTransaction.Date:yyyy-MM-dd}"
                        : "No transactions";
                }, "TransactionsModule.GetHealthAsync");
            }
            catch (Exception ex)
            {
                HandleError(ex, "Health check failed", true);
                result.IsHealthy = false;
                result.Message = $"Health check failed: {ex.Message}";
                result.AdditionalInfo = ex.StackTrace ?? "";
            }

            return result;
        }

        public async Task<List<Transaction>> LoadTransactionsAsync()
        {
            if (CachedTransactions != null)
            {
                ModuleLogger.Log(ModuleName, "Loading transactions from cache", LogLevel.Debug);
                return CachedTransactions;
            }

            ModuleLogger.Log(ModuleName, "Loading transactions from persistence", LogLevel.Info);

            var transactions = await ExecuteSafelyAsync(async () =>
            {
                var loaded = await _transactionPersistence.LoadTransactionsAsync();
                lock (_dataLock)
                {
                    _cachedTransactions = loaded;
                    _lastCacheTime = DateTime.Now;
                }
                return loaded;
            }, "TransactionsModule.LoadTransactionsAsync", new List<Transaction>());

            return transactions;
        }

        public async Task<bool> SaveTransactionsAsync(List<Transaction> transactions)
        {
            ModuleLogger.Log(ModuleName, $"Saving {transactions.Count} transactions...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    await CreateBackupBeforeSaveAsync(transactions);
                    await _transactionPersistence.SaveTransactionsAsync(transactions);

                    lock (_dataLock)
                    {
                        _cachedTransactions = transactions.ToList();
                        _lastCacheTime = DateTime.Now;
                    }
                }, "TransactionsModule.SaveTransactionsAsync");

                ModuleLogger.Log(ModuleName, $"Successfully saved {transactions.Count} transactions", LogLevel.Info);
                return true;
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to save transactions", true);
                return false;
            }
        }

        public async Task<bool> AddTransactionAsync(Transaction transaction)
        {
            if (transaction == null)
            {
                ModuleLogger.Log(ModuleName, "Cannot add null transaction", LogLevel.Warning);
                return false;
            }

            ModuleLogger.Log(ModuleName, $"Adding transaction: {transaction.Description}", LogLevel.Debug);

            try
            {
                var currentTransactions = await LoadTransactionsAsync();
                transaction.Id = currentTransactions.Count > 0
                    ? currentTransactions.Max(t => t.Id) + 1
                    : 1;

                ValidateTransactionAmount(transaction);
                GenerateTransactionHash(transaction);
                currentTransactions.Add(transaction);

                return await SaveTransactionsAsync(currentTransactions);
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to add transaction", true);
                return false;
            }
        }

        private void ValidateTransactionAmount(Transaction transaction)
        {
            if (transaction.Type == TransactionType.Transferencia)
            {
                return;
            }

            if (transaction.Amount < 0)
            {
                ModuleLogger.Log(ModuleName, 
                    $"Invalid negative amount detected: {transaction.Amount}", 
                    LogLevel.Warning);
                throw new InvalidAmountException(transaction.Amount,
                    $"Los montos para ingresos y gastos deben ser positivos. Monto inválido: {transaction.Amount}");
            }
        }

        private void GenerateTransactionHash(Transaction transaction)
        {
            if (transaction == null) return;

            var hashSource = $"{transaction.Date:yyyyMMddHHmmss}-{transaction.Amount}-{transaction.Description}-{transaction.Category}";
            var hash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(hashSource));
            transaction.TransactionHash = BitConverter.ToString(hash).Replace("-", "").Substring(0, 16).ToUpperInvariant();

            ModuleLogger.Log(ModuleName, 
                $"Generated hash for transaction: {transaction.TransactionHash}", 
                LogLevel.Debug);
        }

        public async Task<bool> UpdateTransactionAsync(Transaction transaction)
        {
            if (transaction == null)
            {
                ModuleLogger.Log(ModuleName, "Cannot update null transaction", LogLevel.Warning);
                return false;
            }

            ModuleLogger.Log(ModuleName, $"Updating transaction ID: {transaction.Id}", LogLevel.Debug);

            try
            {
                var currentTransactions = await LoadTransactionsAsync();
                var index = currentTransactions.FindIndex(t => t.Id == transaction.Id);

                if (index >= 0)
                {
                    currentTransactions[index] = transaction;
                    return await SaveTransactionsAsync(currentTransactions);
                }

                ModuleLogger.Log(ModuleName, $"Transaction ID {transaction.Id} not found", LogLevel.Warning);
                return false;
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to update transaction", true);
                return false;
            }
        }

        public async Task<bool> DeleteTransactionAsync(int transactionId)
        {
            ModuleLogger.Log(ModuleName, $"Deleting transaction ID: {transactionId}", LogLevel.Debug);

            try
            {
                var currentTransactions = await LoadTransactionsAsync();
                var transaction = currentTransactions.FirstOrDefault(t => t.Id == transactionId);

                if (transaction != null)
                {
                    currentTransactions.Remove(transaction);
                    return await SaveTransactionsAsync(currentTransactions);
                }

                ModuleLogger.Log(ModuleName, $"Transaction ID {transactionId} not found", LogLevel.Warning);
                return false;
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to delete transaction", true);
                return false;
            }
        }

        private async Task ValidateDataStoreAsync()
        {
            ModuleLogger.Log(ModuleName, "Validating data store...", LogLevel.Debug);

            var testLoad = await _transactionPersistence.LoadTransactionsAsync();
            ModuleLogger.Log(ModuleName,
                $"Data store validation: {testLoad.Count} transactions found",
                testLoad.Count > 0 ? LogLevel.Info : LogLevel.Warning);
        }

        private async Task LoadInitialDataAsync()
        {
            ModuleLogger.Log(ModuleName, "Loading initial data into cache...", LogLevel.Debug);
            await LoadTransactionsAsync();
        }

        private async Task SavePendingChangesAsync()
        {
            if (_cachedTransactions != null)
            {
                ModuleLogger.Log(ModuleName, "Saving pending changes before shutdown...", LogLevel.Info);
                await _transactionPersistence.SaveTransactionsAsync(_cachedTransactions);
            }
        }

        private async Task CreateBackupBeforeSaveAsync(List<Transaction> transactions)
        {
            try
            {
                var backupDir = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "backups",
                    "auto");

                if (!System.IO.Directory.Exists(backupDir))
                {
                    System.IO.Directory.CreateDirectory(backupDir);
                }

                var backupFile = System.IO.Path.Combine(
                    backupDir,
                    $"transactions_backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");

                var backupData = System.Text.Json.JsonSerializer.Serialize(transactions,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                await System.IO.File.WriteAllTextAsync(backupFile, backupData);

                ModuleLogger.Log(ModuleName, $"Backup created: {System.IO.Path.GetFileName(backupFile)}", LogLevel.Debug);
            }
            catch (Exception ex)
            {
                ModuleLogger.Log(ModuleName, $"Backup creation failed: {ex.Message}", LogLevel.Warning);
            }
        }
    }
}
