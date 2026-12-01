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
        // === CAMPOS BÁSICOS (80% - YA IMPLEMENTADO) ===
        public double MonthlyIncome { get; set; }
        public double MonthlyExpenses { get; set; }
        public double MonthlySavings { get; set; }
        public double TotalBalance { get; set; }
        public int TransactionCount { get; set; }
        
        // Campos adicionales para AnalyticsService
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalSavings { get; set; }
        public decimal CurrentSavingsRate { get; set; }
        public decimal AverageMonthlyIncome { get; set; }
        public decimal AverageMonthlyExpenses { get; set; }
        public decimal AverageMonthlySavings { get; set; }
        public int TotalMonths { get; set; }
        public decimal FireTarget { get; set; }
        public decimal FireProgressPercentage { get; set; }
        public int? ProjectedYearsToFire { get; set; }
        public int? ProjectedMonthsToFire { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
        
        // === PROYECCIONES (NUEVO - 100%) ===
        // Proyección a 6 meses
        public double ProjectedIncome6M { get; set; }
        public double ProjectedExpenses6M { get; set; }
        public double ProjectedSavings6M { get; set; }
        public double ProjectedBalance6M { get; set; }
        
        // Proyección a 12 meses
        public double ProjectedIncome12M { get; set; }
        public double ProjectedExpenses12M { get; set; }
        public double ProjectedSavings12M { get; set; }
        public double ProjectedBalance12M { get; set; }
        
        // Proyección FIRE (Financial Independence)
        public double FireTargetAmount { get; set; }
        public double FireProjectedYears { get; set; }
        public DateTime? FireProjectedDate { get; set; }
        public double FireMonthlyPassiveIncome { get; set; }
        
        // === TENDENCIAS (NUEVO - 100%) ===
        // Tendencias de ingresos
        public double IncomeTrend3M { get; set; } // % cambio últimos 3 meses
        public double IncomeTrend6M { get; set; } // % cambio últimos 6 meses
        public double IncomeTrend12M { get; set; } // % cambio últimos 12 meses
        public string IncomeTrendDirection { get; set; } = "Estable"; // Creciendo, Decayendo, Estable
        
        // Tendencias de gastos
        public double ExpenseTrend3M { get; set; }
        public double ExpenseTrend6M { get; set; }
        public double ExpenseTrend12M { get; set; }
        public string ExpenseTrendDirection { get; set; } = "Estable";
        
        // Tendencias de ahorro
        public double SavingsTrend3M { get; set; }
        public double SavingsTrend6M { get; set; }
        public double SavingsTrend12M { get; set; }
        public string SavingsTrendDirection { get; set; } = "Estable";
        
        // Tasa de ahorro tendencias
        public double SavingsRateCurrent { get; set; }
        public double SavingsRateTrend { get; set; }
        public double SavingsRateTarget { get; set; } = 50.0; // Objetivo FIRE
        public double SavingsRateGapToTarget { get; set; }
        
        // Volatilidad y consistencia
        public double IncomeVolatility { get; set; } // Coeficiente de variación
        public double ExpenseVolatility { get; set; }
        public double SavingsConsistency { get; set; } // 0-100, qué tan consistente es el ahorro
        
        // === ANÁLISIS COMPARATIVOS (NUEVO - 100%) ===
        // Comparación mes actual vs mes anterior
        public double IncomeChangeMoM { get; set; } // Month over Month
        public double ExpenseChangeMoM { get; set; }
        public double SavingsChangeMoM { get; set; }
        public double BalanceChangeMoM { get; set; }
        
        // Comparación mes actual vs mismo mes año anterior (Year over Year)
        public double IncomeChangeYoY { get; set; }
        public double ExpenseChangeYoY { get; set; }
        public double SavingsChangeYoY { get; set; }
        public double BalanceChangeYoY { get; set; }
        
        // Comparación promedio móvil
        public double IncomeVsAvg3M { get; set; } // Comparado con promedio 3 meses
        public double IncomeVsAvg6M { get; set; }
        public double IncomeVsAvg12M { get; set; }
        public double ExpenseVsAvg3M { get; set; }
        public double ExpenseVsAvg6M { get; set; }
        public double ExpenseVsAvg12M { get; set; }
        
        // Ranking histórico
        public int IncomeRankThisMonth { get; set; } // Posición entre todos los meses (1 = mejor)
        public int ExpenseRankThisMonth { get; set; } // 1 = menores gastos (mejor)
        public int SavingsRankThisMonth { get; set; } // 1 = mayor ahorro (mejor)
        public int TotalMonthsWithData { get; set; }
        
        // === MÉTRICAS AVANZADAS DE WEALTH OS ===
        // Módulo 1: Diagnóstico Inicial
        public double NetWorth { get; set; }
        public double DebtToIncomeRatio { get; set; }
        public double EmergencyFundMonths { get; set; } // Meses de gastos cubiertos
        public double FinancialIndependenceRatio { get; set; } // % hacia FIRE
        
        // Módulo 9: Resiliencia
        public double StressTestBaseScenario { get; set; }
        public double StressTestAdverseScenario { get; set; }
        public double StressTestSevereScenario { get; set; }
        public double ResilienceScore { get; set; } // 0-100
        
        // === CATEGORÍAS Y ANÁLISIS DE GASTOS ===
        public List<CategoryComparison> TopExpenseCategories { get; set; } = new();
        public List<CategoryComparison> TopIncomeCategories { get; set; } = new();
        public double UncategorizedAmount { get; set; }
        public int UncategorizedCount { get; set; }
        public double UncategorizedPercentage { get; set; }
        
        // === METADATOS ===
        public DateTime CalculatedAt { get; set; } = DateTime.Now;
        public string CalculationPeriod { get; set; } = "Current Month";
        public int DataQualityScore { get; set; } // 0-100, basado en % categorizado
    }

    /// <summary>
    /// Comparación de categoría entre períodos
    /// </summary>
    public class CategoryComparison
    {
        public string Category { get; set; } = string.Empty;
        public double CurrentMonthAmount { get; set; }
        public double PreviousMonthAmount { get; set; }
        public double ChangePercentage { get; set; }
        public double PercentageOfTotal { get; set; }
        public string TrendDirection { get; set; } = "Estable";
        public int Rank { get; set; }
    }
}