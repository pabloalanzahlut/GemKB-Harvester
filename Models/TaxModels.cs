using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class TaxProfile
    {
        public int Id { get; set; }
        public string Country { get; set; } = "General";
        public decimal AnnualGrossIncome { get; set; }
        public string FilingStatus { get; set; } = "Individual"; // Individual, Casado, Empresa
        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }

    public class DeductionOpportunity
    {
        public string Category { get; set; } = string.Empty; // e.g., Salud, Educación, Donaciones
        public string Description { get; set; } = string.Empty;
        public decimal MaxDeductionAmount { get; set; }
        public decimal CurrentSpending { get; set; }
        public decimal PotentialTaxSavings { get; set; }
        public bool IsApplicable { get; set; } = true;
        public double UtilizationPercentage => MaxDeductionAmount > 0 ? (double)(CurrentSpending / MaxDeductionAmount * 100) : 0;
    }

    public class TaxOptimizationResult
    {
        public decimal GrossIncome { get; set; }
        public decimal TaxableIncome { get; set; }
        public decimal EstimatedTax { get; set; }
        public decimal EffectiveTaxRate { get; set; }
        public decimal PotentialSavings { get; set; }
        public List<DeductionOpportunity> Opportunities { get; set; } = new();
        public List<string> Strategies { get; set; } = new();
        public int OptimizationScore { get; set; } // 0-100
        public DateTime AnalysisDate { get; set; } = DateTime.Now;
    }

    public class TaxBracket
    {
        public decimal Threshold { get; set; }
        public decimal Rate { get; set; }
    }
}