using System;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Idea de negocio para evaluación financiera
    /// </summary>
    public class BusinessIdea
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal InitialInvestment { get; set; }
        public decimal EstimatedInvestment { get; set; }
        public decimal RequiredCapital { get; set; }
        public decimal PotentialMonthlyRevenue { get; set; }
        public decimal ExpectedMonthlyIncome { get; set; }
        public decimal EstimatedMonthlyRevenue { get; set; }
        public decimal EstimatedMonthlyExpenses { get; set; }
        public decimal EstimatedMonthlyProfit { get; set; }
        public int BreakEvenMonths { get; set; }
        public int RiskLevel { get; set; } // 1-10
        public int SuitabilityScore { get; set; } // 0-100
        public decimal PotentialRoi { get; set; }
        public decimal Roi { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public BusinessIdea()
        {
            CreatedAt = DateTime.UtcNow;
        }
    }
}
