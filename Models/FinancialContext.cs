using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class FinancialContext
    {
        public List<MonthlyRecord> MonthlyHistory { get; set; } = new();
        public List<BusinessIdea> BusinessIdeas { get; set; } = new();
        public FinancialMetrics Metrics { get; set; } = new();
        public DateTime LastUpdated { get; set; }
    }

    public class MonthlyRecord
    {
        public string Month { get; set; } = string.Empty; // Format: YYYY-MM
        public decimal Income { get; set; }
        public decimal Expenses { get; set; }
        public decimal Savings => Income - Expenses;
    }

    public class BusinessIdea
    {
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // e.g., "Evaluated", "Active"
    }

    public class FinancialMetrics
    {
        public decimal AverageSavingsRate { get; set; }
        public decimal DebtToIncomeRatio { get; set; }
        public List<string> RiskAlerts { get; set; } = new();
    }
}