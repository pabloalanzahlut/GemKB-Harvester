using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Contexto financiero unificado para el análisis de Wealth OS.
    /// Agrega historial, métricas clave y sugerencias de negocio.
    /// </summary>
    public class FinancialContext
    {
        public FinancialSummary CurrentSummary { get; set; } = new();
        public List<MonthlyRecord> MonthlyHistory { get; set; } = new();
        public BusinessContext BusinessContext { get; set; } = new();
        public Dictionary<string, double> KeyMetrics { get; set; } = new(); // Runway, SavingsRate, etc.
        public DateTime LastUpdated { get; set; } = DateTime.Now;
        
        // Propiedades adicionales para Wealth OS
        public List<BusinessIdea> BusinessIdeas { get; set; } = new();
        public FinancialMetrics Metrics { get; set; } = new();
        public List<ModuleResult> ModuleResults { get; set; } = new();
        public List<string> ReferentInsights { get; set; } = new();
        public List<ReferentInsight> ReferentInsightObjects { get; set; } = new();
        public AnalysisPeriod AnalysisPeriod { get; set; } = new();
        public bool IsValid => MonthlyHistory?.Any() == true;
        public string StatusSummary => IsValid ? "Active" : "Empty";
    }

    /// <summary>
    /// Período de análisis financiero
    /// </summary>
    public class AnalysisPeriod
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalMonths { get; set; }
    }

    public class MonthlyMetric
    {
        public string Month { get; set; } = string.Empty; // YYYY-MM
        public decimal Income { get; set; }
        public decimal Expenses { get; set; }
        public decimal Savings { get; set; }
        public double SavingsRate { get; set; }
    }
}