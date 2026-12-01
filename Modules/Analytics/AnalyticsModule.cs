using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.Modules.Analytics
{
    public class AnalyticsModule : ModuleBase
    {
        private readonly AnalyticsService _analyticsService;
        private readonly FinancialDataService _financialService;

        private FinancialSummary? _lastSummary;
        private DateTime _lastCalculationTime = DateTime.MinValue;
        private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);

        public FinancialSummary? LastSummary => _lastSummary;
        public DateTime LastCalculationTime => _lastCalculationTime;

        public AnalyticsModule()
        {
            ModuleName = "AnalyticsModule";
            ModuleVersion = "1.0.0";
            IsCritical = false;
            _financialService = new FinancialDataService(new SqliteDataService());
            _analyticsService = new AnalyticsService(_financialService);
        }

        public override async Task InitializeAsync()
        {
            State = ModuleState.Initializing;
            ModuleLogger.Log(ModuleName, "Initializing analytics module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(async () =>
                {
                    ValidateDependencies();
                    await PerformInitialCalculationAsync();
                }, "AnalyticsModule.InitializeAsync");

                State = ModuleState.Running;
                ModuleLogger.Log(ModuleName, "Analytics module initialized successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to initialize AnalyticsModule", true);
                State = ModuleState.Error;
            }
        }

        public override async Task ShutdownAsync()
        {
            ModuleLogger.Log(ModuleName, "Shutting down analytics module...", LogLevel.Info);

            try
            {
                await ExecuteSafelyAsync(() =>
                {
                    ModuleLogger.Log(ModuleName, "Clearing analytics cache...", LogLevel.Debug);
                    _lastSummary = null;
                    _lastCalculationTime = DateTime.MinValue;
                }, "AnalyticsModule.ShutdownAsync");

                State = ModuleState.Stopped;
                ModuleLogger.Log(ModuleName, "Analytics module shut down successfully", LogLevel.Info);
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
                    var hasRecentData = _lastSummary != null &&
                        DateTime.Now - _lastCalculationTime < _cacheDuration;

                    result.IsHealthy = true;
                    result.Message = hasRecentData
                        ? $"Healthy: Last calculation {_lastCalculationTime:yyyy-MM-dd HH:mm}"
                        : $"Warning: No recent calculations (last: {_lastCalculationTime:yyyy-MM-dd HH:mm})";
                    result.AdditionalInfo = _lastSummary != null
                        ? $"Transactions: {_lastSummary.TransactionCount}, Balance: {_lastSummary.TotalBalance:C}"
                        : "No summary data available";
                }, "AnalyticsModule.GetHealthAsync");
            }
            catch (Exception ex)
            {
                HandleError(ex, "Health check failed", true);
                result.IsHealthy = false;
                result.Message = $"Health check failed: {ex.Message}";
            }

            return result;
        }

        public async Task<FinancialSummary> GetFinancialSummaryAsync(bool forceRecalculate = false)
        {
            try
            {
                if (!forceRecalculate && IsCacheValid())
                {
                    ModuleLogger.Log(ModuleName, "Returning cached financial summary", LogLevel.Debug);
                    return _lastSummary ?? new FinancialSummary();
                }

                ModuleLogger.Log(ModuleName, "Calculating financial summary...", LogLevel.Info);

                return await ExecuteSafelyAsync(async () =>
                {
                    var transactions = await _financialService.GetAllTransactionsAsync();
                    _lastSummary = CalculateSummary(transactions);
                    _lastCalculationTime = DateTime.Now;

                    ModuleLogger.Log(ModuleName,
                        $"Financial summary calculated: {_lastSummary.TransactionCount} transactions",
                        LogLevel.Info);

                    return _lastSummary;
                }, "AnalyticsModule.GetFinancialSummaryAsync", new FinancialSummary());
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to calculate financial summary", true);
                return new FinancialSummary();
            }
        }

        public async Task<HealthScoreResult> GetHealthScoreAsync(bool forceRecalculate = false)
        {
            try
            {
                ModuleLogger.Log(ModuleName, "Calculating health score...", LogLevel.Debug);

                return await ExecuteSafelyAsync(async () =>
                {
                    var score = await _analyticsService.CalculateFinancialHealthScoreAsync();
                    var savingsRate = await _analyticsService.CalculateSavingsRateAsync();

                    return new HealthScoreResult
                    {
                        Score = score,
                        SavingsRate = savingsRate,
                        CalculatedAt = DateTime.Now,
                        Status = GetHealthStatusDescription(score)
                    };
                }, "AnalyticsModule.GetHealthScoreAsync", new HealthScoreResult());
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to calculate health score", true);
                return new HealthScoreResult
                {
                    Score = 0,
                    SavingsRate = 0,
                    CalculatedAt = DateTime.Now,
                    Status = "Error en cálculo"
                };
            }
        }

        public async Task<TrendAnalysisResult> GetTrendAnalysisAsync(int months = 6, bool forceRecalculate = false)
        {
            try
            {
                ModuleLogger.Log(ModuleName, $"Calculating trend analysis for {months} months...", LogLevel.Debug);

                return await ExecuteSafelyAsync(async () =>
                {
                    var transactions = await _financialService.GetAllTransactionsAsync();
                    var trends = AnalyzeTrends(transactions, months);

                    return new TrendAnalysisResult
                    {
                        AnalyzedMonths = months,
                        CalculatedAt = DateTime.Now,
                        IncomeTrend = trends.IncomeTrend,
                        ExpenseTrend = trends.ExpenseTrend,
                        SavingsTrend = trends.SavingsTrend,
                        OverallTrend = trends.OverallTrend,
                        MonthlyData = trends.MonthlyData
                    };
                }, "AnalyticsModule.GetTrendAnalysisAsync", new TrendAnalysisResult());
            }
            catch (Exception ex)
            {
                HandleError(ex, "Failed to calculate trend analysis", true);
                return new TrendAnalysisResult
                {
                    AnalyzedMonths = months,
                    CalculatedAt = DateTime.Now,
                    ErrorMessage = ex.Message
                };
            }
        }

        public void InvalidateCache()
        {
            ModuleLogger.Log(ModuleName, "Invalidating analytics cache", LogLevel.Info);
            _lastCalculationTime = DateTime.MinValue;
        }

        private bool IsCacheValid()
        {
            return _lastSummary != null &&
                DateTime.Now - _lastCalculationTime < _cacheDuration;
        }

        private async Task PerformInitialCalculationAsync()
        {
            try
            {
                await GetFinancialSummaryAsync();
                ModuleLogger.Log(ModuleName, "Initial calculation completed", LogLevel.Debug);
            }
            catch (Exception ex)
            {
                ModuleLogger.Log(ModuleName,
                    $"Initial calculation failed: {ex.Message}",
                    LogLevel.Warning);
            }
        }

        private FinancialSummary CalculateSummary(List<Transaction> transactions)
        {
            var currentMonth = DateTime.Now;
            var monthTransactions = transactions
                .Where(t => t.Date.Year == currentMonth.Year &&
                           t.Date.Month == currentMonth.Month)
                .ToList();

            var cashFlowTransactions = monthTransactions
                .Where(t => !t.IsTransfer)
                .ToList();

            var income = cashFlowTransactions.Where(t => t.IsIncome).Sum(t => (double)t.Amount);
            var expenses = cashFlowTransactions.Where(t => !t.IsIncome).Sum(t => (double)Math.Abs(t.Amount));

            return new FinancialSummary
            {
                MonthlyIncome = income,
                MonthlyExpenses = expenses,
                MonthlySavings = income - expenses,
                TotalBalance = transactions.Sum(t => t.IsIncome ? (double)t.Amount : -(double)t.Amount),
                TransactionCount = monthTransactions.Count
            };
        }

        private TrendData AnalyzeTrends(List<Transaction> transactions, int months)
        {
            var monthlyData = new List<MonthlyData>();
            var currentDate = DateTime.Now;

            for (int i = months - 1; i >= 0; i--)
            {
                var month = currentDate.AddMonths(-i);
                var monthTransactions = transactions
                    .Where(t => t.Date.Year == month.Year && t.Date.Month == month.Month)
                    .ToList();

                var cashFlowTransactions = monthTransactions
                    .Where(t => !t.IsTransfer)
                    .ToList();

                var income = cashFlowTransactions.Where(t => t.IsIncome).Sum(t => (double)t.Amount);
                var expenses = cashFlowTransactions.Where(t => !t.IsIncome).Sum(t => (double)Math.Abs(t.Amount));
                var savings = income - expenses;

                monthlyData.Add(new MonthlyData
                {
                    Year = month.Year,
                    Month = month.Month,
                    Income = income,
                    Expenses = expenses,
                    Savings = savings
                });
            }

            var incomeTrend = CalculateTrendPercentage(monthlyData.Select(m => m.Income));
            var expenseTrend = CalculateTrendPercentage(monthlyData.Select(m => m.Expenses));
            var savingsTrend = CalculateTrendPercentage(monthlyData.Select(m => m.Savings));
            var overallTrend = GetOverallTrendDescription(incomeTrend, expenseTrend, savingsTrend);

            return new TrendData
            {
                MonthlyData = monthlyData,
                IncomeTrend = incomeTrend,
                ExpenseTrend = expenseTrend,
                SavingsTrend = savingsTrend,
                OverallTrend = overallTrend
            };
        }

        private double CalculateTrendPercentage(IEnumerable<double> values)
        {
            var valueList = values.ToList();
            if (valueList.Count < 2)
                return 0;

            var firstHalf = valueList.Take(valueList.Count / 2).Average();
            var secondHalf = valueList.Skip(valueList.Count / 2).Average();

            if (firstHalf == 0)
                return 0;

            return ((secondHalf - firstHalf) / Math.Abs(firstHalf)) * 100;
        }

        private string GetOverallTrendDescription(double incomeTrend, double expenseTrend, double savingsTrend)
        {
            if (savingsTrend > 10)
                return "Mejorando";
            else if (savingsTrend < -10)
                return "Empeorando";
            else
                return "Estable";
        }

        private string GetHealthStatusDescription(int score)
        {
            return score switch
            {
                >= 80 => "Excelente",
                >= 60 => "Bueno",
                >= 40 => "Regular",
                >= 20 => "Atención",
                _ => "Crítico"
            };
        }

        private void ValidateDependencies()
        {
            ModuleLogger.Log(ModuleName, "Validating dependencies...", LogLevel.Debug);

            if (_analyticsService == null)
            {
                throw new InvalidOperationException("AnalyticsService dependency not available");
            }

            if (_financialService == null)
            {
                throw new InvalidOperationException("FinancialDataService dependency not available");
            }
        }
    }

    public class HealthScoreResult
    {
        public int Score { get; set; }
        public decimal SavingsRate { get; set; }
        public DateTime CalculatedAt { get; set; }
        public string Status { get; set; } = "";
        public string? ErrorMessage { get; set; }
    }

    public class TrendAnalysisResult
    {
        public int AnalyzedMonths { get; set; }
        public DateTime CalculatedAt { get; set; }
        public double IncomeTrend { get; set; }
        public double ExpenseTrend { get; set; }
        public double SavingsTrend { get; set; }
        public string OverallTrend { get; set; } = "";
        public List<MonthlyData>? MonthlyData { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class TrendData
    {
        public List<MonthlyData> MonthlyData { get; set; } = new();
        public double IncomeTrend { get; set; }
        public double ExpenseTrend { get; set; }
        public double SavingsTrend { get; set; }
        public string OverallTrend { get; set; } = "";
    }

    public class MonthlyData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public double Income { get; set; }
        public double Expenses { get; set; }
        public double Savings { get; set; }
    }
}
