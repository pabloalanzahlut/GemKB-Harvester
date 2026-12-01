using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class StressTestScenario
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        
        // Factores de ajuste (1.0 = sin cambios)
        public decimal IncomeFactor { get; set; }
        public decimal ExpenseFactor { get; set; }
        public decimal PortfolioFactor { get; set; }

        // Resultados proyectados
        public decimal ProjectedMonthlyIncome { get; set; }
        public decimal ProjectedMonthlyExpenses { get; set; }
        public decimal ProjectedNetWorth { get; set; }
        public decimal MonthlyBurnRate { get; set; } // Gastos - Ingresos (si ingresos < gastos)
        public decimal SurvivalMonths { get; set; }
        public string Status { get; set; } = "Unknown"; // Secure, Warning, Critical
    }

    public class StressTestResult
    {
        public List<StressTestScenario> Scenarios { get; set; } = new();
        public int ResilienceScore { get; set; } // 0-100
        public DateTime AnalysisDate { get; set; } = DateTime.Now;
        public List<string> Recommendations { get; set; } = new();
    }
}