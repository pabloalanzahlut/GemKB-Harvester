using System;

namespace FinanzasPersonal.Models
{
    public class KnowledgeEntry
    {
        public int Id { get; set; }
        public string KbId { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class FinancialSummary
    {
        public double MonthlyIncome { get; set; }
        public double MonthlyExpenses { get; set; }
        public double MonthlySavings { get; set; }
        public double TotalBalance { get; set; }
        public int TransactionCount { get; set; }
    }
}