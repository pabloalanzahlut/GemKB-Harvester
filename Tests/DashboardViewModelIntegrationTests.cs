using Xunit;
using Moq;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FinanzasPersonal.Tests
{
    /// <summary>
    /// 5.2 Tests de Integración con Datos Reales
    /// Carga completa del Dashboard con 10k transacciones en < 2 segundos
    /// </summary>
    public class DashboardViewModelIntegrationTests : IDisposable
    {
        private readonly string _testDatabasePath;
        private readonly SqliteDataService _dataService;
        private readonly FinancialDataService _financialDataService;
        private readonly AnalyticsService _analyticsService;
        private readonly ChartService _chartService;
        private readonly FinancialContextService _financialContextService;

        public DashboardViewModelIntegrationTests()
        {
            _testDatabasePath = Path.Combine(Path.GetTempPath(), $"test_db_{Guid.NewGuid():N}.db");
            _dataService = new SqliteDataService(_testDatabasePath);
            _financialDataService = new FinancialDataService(_dataService);
            _analyticsService = new AnalyticsService(_financialDataService);
            _chartService = new ChartService();
            _financialContextService = new FinancialContextService(_financialDataService, _dataService);
        }

        public void Dispose()
        {
            try
            {
                if (File.Exists(_testDatabasePath))
                {
                    File.Delete(_testDatabasePath);
                }
            }
            catch { /* Ignore cleanup errors */ }
        }

        #region Performance Tests - 10k Transactions

        [Fact]
        public async Task LoadDataAsync_With10000Transactions_CompletesInUnder2Seconds()
        {
            var viewModel = new DashboardViewModel(
                _chartService,
                _financialDataService,
                _analyticsService,
                _financialContextService);

            var transactions = GenerateTransactions(10000);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var stopwatch = Stopwatch.StartNew();
            await viewModel.LoadDataAsync();
            stopwatch.ElapsedMilliseconds;

            Assert.True(stopwatch.ElapsedMilliseconds < 2000,
                $"LoadDataAsync took {stopwatch.ElapsedMilliseconds}ms, expected < 2000ms");
        }

        [Fact]
        public async Task LoadDataAsync_With10000Transactions_AllMetricsCalculated()
        {
            var viewModel = new DashboardViewModel(
                _chartService,
                _financialDataService,
                _analyticsService,
                _financialContextService);

            var transactions = GenerateTransactions(10000);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            await viewModel.LoadDataAsync();

            Assert.Equal(10000, viewModel.TotalTransactions);
            Assert.True(viewModel.HealthScore >= 0 && viewModel.HealthScore <= 100);
            Assert.True(viewModel.SavingsRate >= 0);
        }

        [Fact]
        public async Task LoadDataAsync_With10000Transactions_CorrectCashFlowCalculation()
        {
            var viewModel = new DashboardViewModel(
                _chartService,
                _financialDataService,
                _analyticsService,
                _financialContextService);

            var totalIncome = 500000m;
            var totalExpenses = 300000m;
            var transactions = GenerateTransactionsWithKnownAmounts(5000, totalIncome, 5000, totalExpenses);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            await viewModel.LoadDataAsync();

            var expectedSavings = (double)(totalIncome - totalExpenses);
            Assert.Equal(expectedSavings, viewModel.Summary.MonthlySavings, 0);
        }

        #endregion

        #region Database Integration Tests

        [Fact]
        public async Task SqliteDataService_BulkInsert10000Transactions_Succeeds()
        {
            var transactions = GenerateTransactions(10000);
            var stopwatch = Stopwatch.StartNew();
            await _dataService.BulkInsertTransactionsAsync(transactions);
            stopwatch.ElapsedMilliseconds;

            Assert.True(stopwatch.ElapsedMilliseconds < 5000,
                $"Bulk insert took {stopwatch.ElapsedMilliseconds}ms");
            var loadedTransactions = await _dataService.GetAllTransactionsAsync();
            Assert.Equal(10000, loadedTransactions.Count());
        }

        [Fact]
        public async Task SqliteDataService_GetAllTransactionsAsync_ReturnsCorrectData()
        {
            var expectedTransactions = GenerateTransactions(100);
            await _dataService.BulkInsertTransactionsAsync(expectedTransactions);

            var result = await _dataService.GetAllTransactionsAsync();

            Assert.Equal(100, result.Count());
            foreach (var transaction in result)
            {
                Assert.True(transaction.Id > 0);
                Assert.True(transaction.Amount > 0);
            }
        }

        #endregion

        #region Financial Data Service Integration Tests

        [Fact]
        public async Task FinancialDataService_GetCashFlowAnalysisAsync_ReturnsCorrectAnalysis()
        {
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 5000, IsIncome = true, Date = DateTime.Now },
                new Transaction { Amount = 2000, IsIncome = false, Date = DateTime.Now },
                new Transaction { Amount = 3000, IsIncome = true, Date = DateTime.Now.AddMonths(-1) },
                new Transaction { Amount = 1500, IsIncome = false, Date = DateTime.Now.AddMonths(-1) }
            };
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var analysis = await _financialDataService.GetCashFlowAnalysisAsync(6);

            Assert.NotNull(analysis);
            Assert.True(analysis.AverageMonthlyIncome > 0);
        }

        [Fact]
        public async Task FinancialDataService_GetFinancialHealthReportAsync_ReturnsValidReport()
        {
            var transactions = GenerateTransactions(100);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var report = await _financialDataService.GetFinancialHealthReportAsync();

            Assert.NotNull(report);
            Assert.True(report.HealthScore >= 0 && report.HealthScore <= 100);
            Assert.True(report.SavingsRate >= 0);
        }

        [Fact]
        public async Task FinancialDataService_GetFireProgressAsync_ReturnsValidProgress()
        {
            var transactions = GenerateTransactions(50);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var fireProgress = await _financialDataService.GetFireProgressAsync();

            Assert.NotNull(fireProgress);
            Assert.True(fireProgress.ProgressPercentage >= 0);
        }

        #endregion

        #region Analytics Service Integration Tests

        [Fact]
        public async Task AnalyticsService_CalculateSavingsRateAsync_ReturnsValidRate()
        {
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 5000, IsIncome = true, Date = DateTime.Now },
                new Transaction { Amount = 1000, IsIncome = false, Date = DateTime.Now }
            };
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var savingsRate = await _analyticsService.CalculateSavingsRateAsync();

            Assert.True(savingsRate >= 0 && savingsRate <= 100);
        }

        [Fact]
        public async Task AnalyticsService_CalculateFinancialHealthScoreAsync_ReturnsValidScore()
        {
            var transactions = GenerateTransactions(50);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var healthScore = await _analyticsService.CalculateFinancialHealthScoreAsync();

            Assert.True(healthScore >= 0 && healthScore <= 100);
        }

        [Fact]
        public async Task AnalyticsService_GetTrendAnalysisAsync_ReturnsValidTrend()
        {
            var transactions = GenerateTransactions(100);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var trend = await _analyticsService.GetTrendAnalysisAsync(12);

            Assert.NotNull(trend);
        }

        #endregion

        #region Chart Service Integration Tests

        [Fact]
        public void ChartService_GetIncomeExpenseSeries_WithTransactions_ReturnsSeries()
        {
            var transactions = GenerateTransactions(100);
            var series = _chartService.GetIncomeExpenseSeries(transactions);

            Assert.NotNull(series);
            Assert.True(series.Length > 0);
        }

        [Fact]
        public void ChartService_GetCategoryDistributionSeries_WithTransactions_ReturnsPieSeries()
        {
            var transactions = GenerateTransactions(100);
            var series = _chartService.GetCategoryDistributionSeries(transactions);

            Assert.NotNull(series);
        }

        [Fact]
        public void ChartService_GetXAxes_ReturnsValidAxes()
        {
            var axes = _chartService.GetXAxes();
            Assert.NotNull(axes);
            Assert.True(axes.Length > 0);
        }

        [Fact]
        public void ChartService_GetYAxes_ReturnsValidAxes()
        {
            var axes = _chartService.GetYAxes();
            Assert.NotNull(axes);
            Assert.True(axes.Length > 0);
        }

        #endregion

        #region Stress Tests

        [Fact]
        public async Task LoadDataAsync_ConcurrentRequests_HandlesGracefully()
        {
            var viewModel = new DashboardViewModel(
                _chartService,
                _financialDataService,
                _analyticsService,
                _financialContextService);

            var transactions = GenerateTransactions(5000);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            var tasks = Enumerable.Range(0, 5)
                .Select(_ => viewModel.LoadDataAsync())
                .ToList();

            await Task.WhenAll(tasks);

            Assert.Equal(5000, viewModel.TotalTransactions);
        }

        [Fact]
        public async Task LoadDataAsync_RapidReload_CompletesSuccessfully()
        {
            var viewModel = new DashboardViewModel(
                _chartService,
                _financialDataService,
                _analyticsService,
                _financialContextService);

            var transactions = GenerateTransactions(1000);
            await _dataService.BulkInsertTransactionsAsync(transactions);

            for (int i = 0; i < 10; i++)
            {
                await viewModel.LoadDataAsync();
            }

            Assert.Equal(1000, viewModel.TotalTransactions);
        }

        #endregion

        #region Helper Methods

        private List<Transaction> GenerateTransactions(int count)
        {
            var random = new Random(42);
            var categories = new[] { "Salary", "Food", "Transport", "Utilities", "Entertainment", "Shopping" };
            var transactions = new List<Transaction>();

            for (int i = 0; i < count; i++)
            {
                var isIncome = random.Next(2) == 0;
                transactions.Add(new Transaction
                {
                    Amount = isIncome
                        ? random.Next(1000, 5000)
                        : random.Next(50, 500),
                    IsIncome = isIncome,
                    Category = isIncome ? "Salary" : categories[random.Next(1, categories.Length)],
                    Description = $"Transaction {i}",
                    Date = DateTime.Now.AddDays(-random.Next(0, 365))
                });
            }

            return transactions;
        }

        private List<Transaction> GenerateTransactionsWithKnownAmounts(
            int incomeCount, decimal totalIncome,
            int expenseCount, decimal totalExpense)
        {
            var transactions = new List<Transaction>();
            var incomePerTransaction = totalIncome / incomeCount;
            var expensePerTransaction = totalExpense / expenseCount;

            for (int i = 0; i < incomeCount; i++)
            {
                transactions.Add(new Transaction
                {
                    Amount = incomePerTransaction,
                    IsIncome = true,
                    Category = "Salary",
                    Description = $"Income {i}",
                    Date = DateTime.Now.AddDays(-i)
                });
            }

            for (int i = 0; i < expenseCount; i++)
            {
                transactions.Add(new Transaction
                {
                    Amount = expensePerTransaction,
                    IsIncome = false,
                    Category = "Food",
                    Description = $"Expense {i}",
                    Date = DateTime.Now.AddDays(-i)
                });
            }

            return transactions;
        }

        #endregion
    }
}
