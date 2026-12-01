using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Métricas financieras calculadas
    /// </summary>
    public class FinancialMetrics
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalSavings { get; set; }
        public decimal AverageSavingsRate { get; set; }
        public decimal AverageMonthlyIncome { get; set; }
        public decimal AverageMonthlyExpenses { get; set; }
        public decimal AverageMonthlySavings { get; set; }
        public int MonthsTracked { get; set; }
        public decimal FireTarget { get; set; }
        public decimal FireProgress { get; set; }
        public decimal FireProgressPercentage => FireProgress;
        public double EmergencyFundMonths { get; set; }
        public int? YearsToFire { get; set; }
        public int? MonthsToFire { get; set; }
        public decimal CashFlow { get; set; }

        // Métricas avanzadas adicionales
        public int HealthScore { get; set; }
        public double DebtToIncomeRatio { get; set; }
        public double SavingsTrendPercentage { get; set; }
        public List<string> RiskAlerts { get; set; } = new();
        public decimal TotalIncomeYTD { get; set; }
        public decimal TotalExpensesYTD { get; set; }
        public decimal TotalSavingsYTD { get; set; }
        public string? BestMonth { get; set; }
        public string? WorstMonth { get; set; }
        public double ConsistencyScore { get; set; }
    }
}
