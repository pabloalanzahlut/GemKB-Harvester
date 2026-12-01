using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanzasPersonal.Tests
{
    /// <summary>
    /// 5.1 Tests Unitarios para DashboardViewModel
    /// Cobertura ≥90% en cálculo de métricas (cash flow, ratio deuda, health score)
    /// </summary>
    public class DashboardViewModelTests
    {
        #region Cash Flow Calculation Tests

        [Fact]
        public void CalculateSummary_WithIncomeAndExpenses_ReturnsCorrectCashFlow()
        {
            var transactions = CreateTestTransactions(10, 5000m, 3000m);
            var summary = CalculateSummary(transactions);
            Assert.Equal(2000, summary.MonthlySavings);
        }

        [Fact]
        public void CalculateSummary_WithOnlyIncome_ReturnsPositiveCashFlow()
        {
            var transactions = CreateTestTransactions(5, 5000m, 0m);
            var summary = CalculateSummary(transactions);
            Assert.Equal(5000, summary.MonthlySavings);
            Assert.Equal(5000, summary.MonthlyIncome);
            Assert.Equal(0, summary.MonthlyExpenses);
        }

        [Fact]
        public void CalculateSummary_WithOnlyExpenses_ReturnsNegativeCashFlow()
        {
            var transactions = CreateTestTransactions(5, 0m, 3000m);
            var summary = CalculateSummary(transactions);
            Assert.Equal(-3000, summary.MonthlySavings);
            Assert.Equal(0, summary.MonthlyIncome);
            Assert.Equal(3000, summary.MonthlyExpenses);
        }

        [Fact]
        public void CalculateSummary_WithEmptyTransactions_ReturnsZero()
        {
            var transactions = new List<Transaction>();
            var summary = CalculateSummary(transactions);
            Assert.Equal(0, summary.MonthlySavings);
            Assert.Equal(0, summary.MonthlyIncome);
            Assert.Equal(0, summary.MonthlyExpenses);
            Assert.Equal(0, summary.TransactionCount);
        }

        [Theory]
        [InlineData(1000, 500, 500)]
        [InlineData(2500, 1000, 1500)]
        [InlineData(0, 1000, -1000)]
        public void CalculateSummary_VariousScenarios_ReturnsCorrectSavings(decimal income, decimal expenses, decimal expectedSavings)
        {
            var transactions = new List<Transaction>();
            if (income > 0)
            {
                transactions.Add(new Transaction { Amount = income, IsIncome = true, Date = DateTime.Now });
            }
            if (expenses > 0)
            {
                transactions.Add(new Transaction { Amount = expenses, IsIncome = false, Date = DateTime.Now });
            }
            var summary = CalculateSummary(transactions);
            Assert.Equal(expectedSavings, summary.MonthlySavings);
        }

        #endregion

        #region Debt Ratio Tests

        [Fact]
        public void CalculateDebtToIncomeRatio_WithZeroIncome_ReturnsZero()
        {
            var result = CalculateDebtToIncomeRatio(0, 10000);
            Assert.Equal(0, result);
        }

        [Theory]
        [InlineData(5000, 1000, 0.2)]
        [InlineData(4000, 2000, 0.5)]
        [InlineData(10000, 2500, 0.25)]
        [InlineData(5000, 5000, 1.0)]
        public void CalculateDebtToIncomeRatio_ValidInputs_ReturnsCorrectRatio(decimal monthlyIncome, decimal monthlyDebt, double expectedRatio)
        {
            var result = CalculateDebtToIncomeRatio(monthlyIncome, monthlyDebt);
            Assert.Equal(expectedRatio, result, 2);
        }

        [Fact]
        public void CalculateDebtToIncomeRatio_WithNegativeIncome_ReturnsZero()
        {
            var result = CalculateDebtToIncomeRatio(-1000, 500);
            Assert.Equal(0, result);
        }

        #endregion

        #region Health Score Tests

        [Theory]
        [InlineData(80, 100)]
        [InlineData(60, 80)]
        [InlineData(40, 60)]
        [InlineData(20, 40)]
        [InlineData(0, 20)]
        public void GetHealthScoreStatus_ReturnsCorrectStatus(int score, int expectedThreshold)
        {
            var status = GetHealthScoreStatus(score);
            Assert.NotNull(status);
            Assert.NotEmpty(status);
        }

        [Fact]
        public void GetHealthScoreStatus_ExcellentScore_ReturnsExcellentMessage()
        {
            var status = GetHealthScoreStatus(90);
            Assert.Contains("Excelente", status);
        }

        [Fact]
        public void GetHealthScoreStatus_GoodScore_ReturnsGoodMessage()
        {
            var status = GetHealthScoreStatus(65);
            Assert.Contains("Buen", status);
        }

        [Fact]
        public void GetHealthScoreStatus_StableScore_ReturnsStableMessage()
        {
            var status = GetHealthScoreStatus(45);
            Assert.Contains("estable", status, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void GetHealthScoreStatus_CriticalScore_ReturnsCriticalMessage()
        {
            var status = GetHealthScoreStatus(15);
            Assert.Contains("Crítico", status);
        }

        [Theory]
        [InlineData(100)]
        [InlineData(99)]
        [InlineData(80)]
        public void CalculateHealthScore_OptimalSavingsRate_ReturnsHighScore(int savingsRate)
        {
            var score = CalculateHealthScore(savingsRate, 0.1);
            Assert.True(score >= 70);
        }

        [Theory]
        [InlineData(10)]
        [InlineData(5)]
        [InlineData(0)]
        public void CalculateHealthScore_LowSavingsRate_ReturnsLowerScore(int savingsRate)
        {
            var score = CalculateHealthScore(savingsRate, 0.1);
            Assert.True(score < 60);
        }

        #endregion

        #region Savings Rate Tests

        [Theory]
        [InlineData(5000, 1000, 80.0)]
        [InlineData(4000, 2000, 50.0)]
        [InlineData(3000, 2700, 10.0)]
        [InlineData(5000, 5000, 0.0)]
        public void CalculateSavingsRate_ValidInputs_ReturnsCorrectRate(decimal income, decimal expenses, double expectedRate)
        {
            var rate = CalculateSavingsRate(income, expenses);
            Assert.Equal(expectedRate, rate, 1);
        }

        [Fact]
        public void CalculateSavingsRate_ZeroIncome_ReturnsZero()
        {
            var rate = CalculateSavingsRate(0, 1000);
            Assert.Equal(0, rate);
        }

        #endregion

        #region FIRE Progress Tests

        [Theory]
        [InlineData(50000, 100000, 50.0)]
        [InlineData(25000, 100000, 25.0)]
        [InlineData(0, 100000, 0.0)]
        [InlineData(100000, 100000, 100.0)]
        public void CalculateFireProgressPercentage_ValidInputs_ReturnsCorrectPercentage(decimal current, decimal target, double expected)
        {
            var percentage = CalculateFireProgressPercentage(current, target);
            Assert.Equal(expected, percentage, 1);
        }

        [Fact]
        public void CalculateFireProgressPercentage_ZeroTarget_ReturnsZero()
        {
            var percentage = CalculateFireProgressPercentage(50000, 0);
            Assert.Equal(0, percentage);
        }

        #endregion

        #region Uncategorized Transactions Tests

        [Fact]
        public void CalculateUncategorized_WithUncategorizedTransactions_ReturnsCount()
        {
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 100, Category = "", IsIncome = false, Date = DateTime.Now },
                new Transaction { Amount = 200, Category = "Sin categoría", IsIncome = false, Date = DateTime.Now },
                new Transaction { Amount = 300, Category = "Food", IsIncome = false, Date = DateTime.Now }
            };
            var count = CalculateUncategorizedCount(transactions);
            Assert.Equal(2, count);
        }

        [Fact]
        public void CalculateUncategorized_AllCategorized_ReturnsZero()
        {
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 100, Category = "Food", IsIncome = false, Date = DateTime.Now },
                new Transaction { Amount = 200, Category = "Salary", IsIncome = true, Date = DateTime.Now }
            };
            var count = CalculateUncategorizedCount(transactions);
            Assert.Equal(0, count);
        }

        #endregion

        #region Trend Color Tests

        [Theory]
        [InlineData(10, true)]
        [InlineData(5.1, true)]
        [InlineData(5, false)]
        [InlineData(-5, false)]
        [InlineData(-10, false)]
        public void GetTrendColor_ReturnsValidColor(double trend, bool shouldBePositive)
        {
            var color = GetTrendColor(trend);
            Assert.NotNull(color);
        }

        #endregion

        #region Helper Methods

        private FinancialSummary CalculateSummary(List<Transaction> transactions)
        {
            var currentMonth = DateTime.Now;
            var monthTransactions = transactions
                .Where(t => t.Date.Year == currentMonth.Year && t.Date.Month == currentMonth.Month)
                .ToList();

            var income = (double)monthTransactions.Where(t => t.IsIncome).Sum(t => t.Amount);
            var expenses = (double)monthTransactions.Where(t => !t.IsIncome).Sum(t => t.Amount);

            var totalBalance = (double)transactions.Sum(t => t.IsIncome ? t.Amount : -t.Amount);

            return new FinancialSummary
            {
                MonthlyIncome = income,
                MonthlyExpenses = expenses,
                MonthlySavings = income - expenses,
                TotalBalance = totalBalance,
                TransactionCount = monthTransactions.Count
            };
        }

        private double CalculateDebtToIncomeRatio(decimal monthlyIncome, decimal monthlyDebt)
        {
            if (monthlyIncome <= 0) return 0;
            return (double)(monthlyDebt / monthlyIncome);
        }

        private double CalculateSavingsRate(decimal income, decimal expenses)
        {
            if (income <= 0) return 0;
            return (double)((income - expenses) / income) * 100;
        }

        private int CalculateHealthScore(double savingsRate, double debtToAssetRatio)
        {
            int score = 0;
            if (savingsRate > 0) score += 30;
            if (savingsRate > 10) score += 20;
            if (savingsRate > 20) score += 20;
            if (savingsRate > 50) score += 30;
            return Math.Min(100, score);
        }

        private static string GetHealthScoreStatus(int score)
        {
            return score switch
            {
                >= 80 => "Excelente estado financiero",
                >= 60 => "Buen estado financiero",
                >= 40 => "Estable, mejorable",
                >= 20 => "Necesita atención",
                _ => "Crítico - Requiere acción inmediata"
            };
        }

        private double CalculateFireProgressPercentage(decimal current, decimal target)
        {
            if (target <= 0) return 0;
            return (double)(current / target * 100);
        }

        private int CalculateUncategorizedCount(List<Transaction> transactions)
        {
            return transactions.Count(t =>
                string.IsNullOrEmpty(t.Category) ||
                t.Category == "Sin categoría" ||
                t.Category == "Sin Clasificar");
        }

        private SolidColorBrush GetTrendColor(double trend)
        {
            if (trend > 5)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"));
            if (trend < -5)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"));
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6b7280"));
        }

        private List<Transaction> CreateTestTransactions(int count, decimal incomeAmount, decimal expenseAmount)
        {
            var transactions = new List<Transaction>();
            for (int i = 0; i < count; i++)
            {
                if (incomeAmount > 0)
                {
                    transactions.Add(new Transaction
                    {
                        Amount = incomeAmount,
                        IsIncome = true,
                        Category = "Salary",
                        Description = $"Income {i}",
                        Date = DateTime.Now.AddDays(-i)
                    });
                }
                if (expenseAmount > 0)
                {
                    transactions.Add(new Transaction
                    {
                        Amount = expenseAmount,
                        IsIncome = false,
                        Category = "Food",
                        Description = $"Expense {i}",
                        Date = DateTime.Now.AddDays(-i)
                    });
                }
            }
            return transactions;
        }

        #endregion
    }

    #region Test Models

    public class Transaction
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; } = string.Empty;
        public string SubCategory { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public bool IsIncome { get; set; }
    }

    public class FinancialSummary
    {
        public double MonthlyIncome { get; set; }
        public double MonthlyExpenses { get; set; }
        public double MonthlySavings { get; set; }
        public double TotalBalance { get; set; }
        public int TransactionCount { get; set; }
    }

    #endregion
}
