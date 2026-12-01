using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Representa el resultado del análisis de uno de los 12 módulos de Wealth OS.
    /// </summary>
    public class ModuleResult
    {
        public int ModuleNumber { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Healthy, Warning, Critical, Pending
        public bool IsCompleted { get; set; }
        public double Score { get; set; } // 0-100
        public List<string> Insights { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
        public Dictionary<string, object> Metrics { get; set; } = new();
        public DateTime AnalyzedDate { get; set; } = DateTime.Now;
        public DateTime AnalyzedAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Insight derivado de la filosofía de uno de los 18 referentes históricos.
    /// </summary>
    public class ReferentInsight
    {
        public string ReferentName { get; set; } = string.Empty;
        public string CorePrinciple { get; set; } = string.Empty;
        public string ActionableAdvice { get; set; } = string.Empty;
        public string SourceContext { get; set; } = string.Empty;
        public int RelevanceScore { get; set; } // 0-100
    }

    /// <summary>
    /// Sugerencia de modelo de negocio (Módulo 6 - Vehículos de Inversión/Ingreso).
    /// </summary>
    public class BusinessModelSuggestion
    {
        public string ModelName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // Digital, Real Estate, Service, etc.
        public string Complexity { get; set; } = "Medium";
        public decimal InitialInvestment { get; set; }
        public decimal PotentialRoi { get; set; }
        public string RiskLevel { get; set; } = "Medium";
        public List<string> RequiredSkills { get; set; } = new();
        public string Description { get; set; } = string.Empty;
        public string EstimatedTimeCommitment { get; set; } = "Variable"; // e.g. "5-10h/week"
        public string Scalability { get; set; } = "Medium"; // Low, Medium, High, Exponential
    }
}