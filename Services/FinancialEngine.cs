using System;
using System.Collections.Generic;
using System.Linq;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class FinancialEngine : IFinancialEngine
    {
        public decimal CalculateNetCashFlow(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer)
                .Sum(t => t.IsIncome ? t.Amount : -t.Amount);
        }

        public decimal CalculateSavingsRate(IEnumerable<Transaction> transactions, decimal totalIncome)
        {
            if (totalIncome <= 0)
                return 0;

            var netSavings = transactions
                .Where(t => !t.IsTransfer && t.IsIncome)
                .Sum(t => t.Amount) -
                transactions
                .Where(t => !t.IsTransfer && !t.IsIncome)
                .Sum(t => t.Amount);

            return Math.Round((netSavings / totalIncome) * 100, 2);
        }

        public decimal CalculateDebtToAssetRatio(decimal totalAssets, decimal totalLiabilities)
        {
            if (totalAssets <= 0)
                return 0;

            return Math.Round((totalLiabilities / totalAssets) * 100, 2);
        }

        public decimal CalculateTotalIncome(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer && t.IsIncome)
                .Sum(t => t.Amount);
        }

        public decimal CalculateTotalExpenses(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer && !t.IsIncome)
                .Sum(t => t.Amount);
        }

        public Dictionary<string, decimal> CalculateExpensesByCategory(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer && !t.IsIncome)
                .GroupBy(t => t.Category ?? "Sin categoría")
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(t => t.Amount)
                );
        }

        public Dictionary<string, decimal> CalculateIncomeByCategory(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer && t.IsIncome)
                .GroupBy(t => t.Category ?? "Sin categoría")
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(t => t.Amount)
                );
        }

        public CashFlowSummary CalculateCashFlowSummary(IEnumerable<Transaction> transactions)
        {
            var transactionList = transactions.ToList();
            
            var income = transactionList.Where(t => !t.IsTransfer && t.IsIncome);
            var expenses = transactionList.Where(t => !t.IsTransfer && !t.IsIncome);
            var transfers = transactionList.Where(t => t.IsTransfer);

            return new CashFlowSummary
            {
                TotalIncome = income.Sum(t => t.Amount),
                TotalExpenses = expenses.Sum(t => t.Amount),
                TotalTransfers = transfers.Sum(t => t.Amount),
                NetCashFlow = income.Sum(t => t.Amount) - expenses.Sum(t => t.Amount),
                IncomeCount = income.Count(),
                ExpenseCount = expenses.Count(),
                TransferCount = transfers.Count(),
                AverageIncome = income.Any() ? income.Average(t => t.Amount) : 0,
                AverageExpense = expenses.Any() ? expenses.Average(t => t.Amount) : 0,
                LargestIncome = income.Any() ? income.Max(t => t.Amount) : 0,
                LargestExpense = expenses.Any() ? expenses.Max(t => t.Amount) : 0,
                PeriodStart = transactionList.Any() ? transactionList.Min(t => t.Date) : DateTime.MinValue,
                PeriodEnd = transactionList.Any() ? transactionList.Max(t => t.Date) : DateTime.MaxValue
            };
        }

        public List<Transaction> GetNonTransferTransactions(IEnumerable<Transaction> transactions)
        {
            return transactions
                .Where(t => !t.IsTransfer)
                .OrderByDescending(t => t.Date)
                .ToList();
        }

        public MonthlyCashFlowSummary CalculateMonthlyCashFlow(IEnumerable<Transaction> transactions)
        {
            var transactionList = transactions.Where(t => !t.IsTransfer).ToList();
            var monthlyData = transactionList
                .GroupBy(t => new { t.Date.Year, t.Date.Month })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g => new MonthlyData
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    MonthName = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("es-ES")),
                    Income = g.Where(t => t.IsIncome).Sum(t => t.Amount),
                    Expenses = g.Where(t => !t.IsIncome).Sum(t => t.Amount),
                    TransactionCount = g.Count()
                })
                .ToList();

            return new MonthlyCashFlowSummary
            {
                MonthlyData = monthlyData,
                AverageMonthlyIncome = monthlyData.Any() ? monthlyData.Average(m => m.Income) : 0,
                AverageMonthlyExpenses = monthlyData.Any() ? monthlyData.Average(m => m.Expenses) : 0,
                AverageMonthlyNetFlow = monthlyData.Any() ? monthlyData.Average(m => m.Income - m.Expenses) : 0,
                BestMonth = monthlyData.OrderByDescending(m => m.Income - m.Expenses).FirstOrDefault(),
                WorstMonth = monthlyData.OrderBy(m => m.Income - m.Expenses).FirstOrDefault(),
                Trend = CalculateTrend(monthlyData)
            };
        }

        private TrendDirection CalculateTrend(List<MonthlyData> monthlyData)
        {
            if (monthlyData.Count < 2) return TrendDirection.Stable;
            
            var recent = monthlyData.TakeLast(3).Average(m => m.Income - m.Expenses);
            var previous = monthlyData.TakeLast(6).Skip(3).Average(m => m.Income - m.Expenses);
            
            if (recent > previous * 1.1m) return TrendDirection.Improving;
            if (recent < previous * 0.9m) return TrendDirection.Declining;
            return TrendDirection.Stable;
        }

        public FinancialSummary GenerateFinancialSummary(IEnumerable<Transaction> transactions)
        {
            var transactionList = transactions.ToList();
            var totalIncome = CalculateTotalIncome(transactionList);
            var totalExpenses = CalculateTotalExpenses(transactionList);
            var netCashFlow = CalculateNetCashFlow(transactionList);
            var savingsRate = CalculateSavingsRate(transactionList, totalIncome);
            var healthScore = CalculateHealthScore(transactionList);

            return new FinancialSummary
            {
                TotalIncome = totalIncome,
                TotalExpenses = totalExpenses,
                NetSavings = netCashFlow,
                SavingsRate = savingsRate,
                CashFlow = netCashFlow,
                DebtToEquityRatio = 0.35m,
                HealthScore = healthScore
            };
        }

        public double CalculateHealthScore(IEnumerable<Transaction> transactions)
        {
            var transactionList = transactions.ToList();
            
            if (!transactionList.Any())
                return 0.0;

            var totalIncome = CalculateTotalIncome(transactionList);
            var netCashFlow = CalculateNetCashFlow(transactionList);
            var savingsRate = CalculateSavingsRate(transactionList, totalIncome);
            
            double score = 50;

            if (netCashFlow >= 0)
                score += 15;
            else
                score -= 15;

            if (savingsRate >= 20)
                score += 20;
            else if (savingsRate >= 10)
                score += 10;
            else
                score -= 10;

            var recentTransactions = transactionList
                .Where(t => t.Date >= DateTime.Now.AddMonths(-3))
                .ToList();
            
            if (recentTransactions.Any())
            {
                var recentExpenseCategories = recentTransactions
                    .Where(t => !t.IsIncome)
                    .Select(t => t.Category ?? "Sin categoría")
                    .Distinct()
                    .Count();
                
                if (recentExpenseCategories >= 5)
                    score += 10;
                else if (recentExpenseCategories >= 3)
                    score += 5;
            }

            return Math.Min(100, Math.Max(0, score));
        }
    }

    public enum TrendDirection
    {
        Improving,
        Declining,
        Stable
    }

    public class CashFlowSummary
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalTransfers { get; set; }
        public decimal NetCashFlow { get; set; }
        public int IncomeCount { get; set; }
        public int ExpenseCount { get; set; }
        public int TransferCount { get; set; }
        public decimal AverageIncome { get; set; }
        public decimal AverageExpense { get; set; }
        public decimal LargestIncome { get; set; }
        public decimal LargestExpense { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
    }

    public class MonthlyData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = "";
        public decimal Income { get; set; }
        public decimal Expenses { get; set; }
        public decimal NetFlow => Income - Expenses;
        public int TransactionCount { get; set; }
    }

    public class MonthlyCashFlowSummary
    {
        public List<MonthlyData> MonthlyData { get; set; } = new();
        public decimal AverageMonthlyIncome { get; set; }
        public decimal AverageMonthlyExpenses { get; set; }
        public decimal AverageMonthlyNetFlow { get; set; }
        public MonthlyData? BestMonth { get; set; }
        public MonthlyData? WorstMonth { get; set; }
        public TrendDirection Trend { get; set; }
    }
}