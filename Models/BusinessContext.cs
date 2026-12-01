using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Contexto de negocios del Wealth OS.
    /// Evalúa la viabilidad de diferentes modelos de negocio para el usuario.
    /// </summary>
    public class BusinessContext
    {
        public List<EvaluatedBusinessModel> EvaluatedModels { get; set; } = new();
        public Dictionary<string, double> MarketTrends { get; set; } = new();
        public DateTime LastAnalysisDate { get; set; } = DateTime.Now;
        public List<string> BusinessTypes { get; set; } = new();
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// Modelo de negocio evaluado con métricas personalizadas para el usuario.
    /// </summary>
    public class EvaluatedBusinessModel : BusinessModelSuggestion
    {
        public string Type { get; set; } = string.Empty;
        public double SuitabilityScore { get; set; } // 0-100
        public decimal CapitalGap { get; set; }
        public List<string> MissingSkills { get; set; } = new();
        public string Status { get; set; } = "Pending"; // Recommended, Viable, High Risk
        public string ActionPlan { get; set; } = string.Empty;
        public decimal EstimatedMonthlyNetProfit { get; set; }
        public int TimeToBreakEvenMonths { get; set; }
        public BusinessModelProjection Projection { get; set; } = new();
    }

    public class BusinessModelProjection
    {
        public decimal Year1Revenue { get; set; }
        public decimal Year1Profit { get; set; }
        public decimal Year3Profit { get; set; }
        public decimal Year5Profit { get; set; }
    }
}