using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using Serilog;

namespace FinanzasPersonal.Core.Services
{
    /// <summary>
    /// Servicio para gestionar el FinancialContext enriquecido con datos históricos y modelos de negocio.
    /// Integra Wealth OS Modules 1, 2, 6, 9, 11 para análisis completo.
    /// </summary>
    public interface IFinancialContextService
    {
        Task<FinancialContext> BuildCompleteContextAsync();
        Task<FinancialContext> GetHistoricalContextAsync(int months = 12);
        Task UpdateBusinessIdeasAsync(List<BusinessIdea> ideas);
        Task<List<ModuleResult>> AnalyzeAllModulesAsync();
        FinancialMetrics CalculateAdvancedMetrics(List<MonthlyRecord> history);
        string GenerateContextSummary(FinancialContext context);
    }

    public class FinancialContextService : IFinancialContextService
    {
        private readonly FinancialDataService _financialDataService;
        private readonly SqliteDataService _dataService;

        public FinancialContextService(FinancialDataService financialDataService, SqliteDataService dataService)
        {
            _financialDataService = financialDataService ?? throw new ArgumentNullException(nameof(financialDataService));
            _dataService = dataService ?? throw new ArgumentNullException(nameof(dataService));
        }

        /// <summary>
        /// Construye el contexto financiero COMPLETO integrando todos los módulos Wealth OS.
        /// Incluye: MonthlyHistory, BusinessIdeas, FinancialMetrics, ModuleResults
        /// </summary>
        public async Task<FinancialContext> BuildCompleteContextAsync()
        {
            try
            {
                Log.Information("Building complete FinancialContext with Wealth OS integration...");

                // 1. Obtener datos históricos (Módulo 1 & 2)
                var monthlyHistory = await BuildMonthlyHistoryAsync(12);

                // 2. Obtener ideas de negocio evaluadas (Módulo 6)
                var businessIdeas = await LoadBusinessIdeasAsync();

                // 3. Calcular métricas avanzadas (Módulo 11)
                var metrics = CalculateAdvancedMetrics(monthlyHistory);

                // 4. Analizar todos los módulos
                var moduleResults = await AnalyzeAllModulesAsync();

                // 5. Construir contexto completo
                var context = new FinancialContext
                {
                    MonthlyHistory = monthlyHistory,
                    BusinessIdeas = businessIdeas,
                    Metrics = metrics,
                    ModuleResults = moduleResults,
                    ReferentInsights = GenerateReferentInsights(metrics).Select(r => $"{r.ReferentName}: {r.ActionableAdvice}").ToList(),
                    ReferentInsightObjects = GenerateReferentInsights(metrics),
                    LastUpdated = DateTime.Now,
                    AnalysisPeriod = new AnalysisPeriod
                    {
                        StartDate = monthlyHistory.Any() ? new DateTime(monthlyHistory.First().Year, monthlyHistory.First().Month, 1) : DateTime.Now.AddMonths(-12),
                        EndDate = DateTime.Now,
                        TotalMonths = monthlyHistory.Count
                    }
                };

                Log.Information("FinancialContext built successfully. Months: {Months}, BusinessIdeas: {Ideas}, HealthScore: {Score}",
                    monthlyHistory.Count, businessIdeas.Count, metrics.HealthScore);

                return context;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error building FinancialContext");
                return GetDefaultContext();
            }
        }

        /// <summary>
        /// Obtiene contexto histórico de los últimos N meses para análisis de tendencias.
        /// </summary>
        public async Task<FinancialContext> GetHistoricalContextAsync(int months = 12)
        {
            var monthlyHistory = await BuildMonthlyHistoryAsync(months);
            var metrics = CalculateAdvancedMetrics(monthlyHistory);

            return new FinancialContext
            {
                MonthlyHistory = monthlyHistory,
                BusinessIdeas = new List<BusinessIdea>(),
                Metrics = metrics,
                LastUpdated = DateTime.Now
            };
        }

        /// <summary>
        /// Actualiza las ideas de negocio evaluadas (Módulo 6: Vehículos FIRE).
        /// </summary>
        public async Task UpdateBusinessIdeasAsync(List<BusinessIdea> ideas)
        {
            // Persistir en base de datos (implementación futura)
            Log.Information("Updated {Count} business ideas", ideas.Count);
            await Task.CompletedTask;
        }

        /// <summary>
        /// Analiza todos los módulos Wealth OS y devuelve resultados estructurados.
        /// </summary>
        public async Task<List<ModuleResult>> AnalyzeAllModulesAsync()
        {
            var results = new List<ModuleResult>();

            try
            {
                // Módulo 1: Diagnóstico Inicial
                var healthReport = await _financialDataService.GetFinancialHealthReportAsync();
                results.Add(new ModuleResult
                {
                    ModuleNumber = 1,
                    ModuleName = "Diagnóstico Inicial",
                    Status = healthReport.HealthScore >= 70 ? "Healthy" : healthReport.HealthScore >= 40 ? "Warning" : "Critical",
                    Score = healthReport.HealthScore,
                    Recommendations = GenerateModule1Recommendations(healthReport),
                    Metrics = new Dictionary<string, object>
                    {
                        { "NetWorth", healthReport.NetWorth },
                        { "DebtToAssetRatio", healthReport.DebtToAssetRatio },
                        { "MonthlyCashFlow", healthReport.MonthlySavings }
                    }
                });

                // Módulo 2: Cash Flow & Automatización
                var cashFlow = await _financialDataService.GetCashFlowAnalysisAsync(6);
                results.Add(new ModuleResult
                {
                    ModuleNumber = 2,
                    ModuleName = "Cash Flow & Automatización",
                    Status = cashFlow.AverageSavingsRate >= 50 ? "Healthy" : cashFlow.AverageSavingsRate >= 20 ? "Warning" : "Critical",
                    Score = Math.Min(100, (int)(cashFlow.AverageSavingsRate * 2)),
                    Recommendations = GenerateModule2Recommendations(cashFlow),
                    Metrics = new Dictionary<string, object>
                    {
                        { "SavingsRate", cashFlow.AverageSavingsRate },
                        { "Trend", cashFlow.TrendDirection },
                        { "AvgMonthlySavings", cashFlow.AverageMonthlySavings }
                    }
                });

                // Módulo 5: Estrategias FIRE
                var fireProgress = await _financialDataService.GetFireProgressAsync();
                results.Add(new ModuleResult
                {
                    ModuleNumber = 5,
                    ModuleName = "Estrategias FIRE",
                    Status = fireProgress.OnTrack ? "Healthy" : fireProgress.ProgressPercentage > 10 ? "Warning" : "Critical",
                    Score = Math.Min(100, (int)fireProgress.ProgressPercentage),
                    Recommendations = GenerateModule5Recommendations(fireProgress),
                    Metrics = new Dictionary<string, object>
                    {
                        { "ProgressPercentage", fireProgress.ProgressPercentage },
                        { "YearsToFire", fireProgress.YearsToFire },
                        { "TargetNetWorth", fireProgress.TargetNetWorth }
                    }
                });

                // Módulo 9: Resiliencia Financiera
                var emergencyMonths = healthReport.MonthlySavings > 0 ? healthReport.NetWorth / healthReport.MonthlySavings : 0;
                results.Add(new ModuleResult
                {
                    ModuleNumber = 9,
                    ModuleName = "Resiliencia Financiera",
                    Status = emergencyMonths >= 12 ? "Healthy" : emergencyMonths >= 6 ? "Warning" : "Critical",
                    Score = Math.Min(100, (int)(emergencyMonths * 8.33)), // 12 meses = 100 puntos
                    Recommendations = GenerateModule9Recommendations(emergencyMonths),
                    Metrics = new Dictionary<string, object>
                    {
                        { "EmergencyFundMonths", emergencyMonths },
                        { "CanSurvive12Months", emergencyMonths >= 12 },
                        { "CanSurvive6Months", emergencyMonths >= 6 }
                    }
                });

                // Módulo 11: KPIs
                var kpis = await _financialDataService.GetKeyPerformanceIndicatorsAsync();
                results.Add(new ModuleResult
                {
                    ModuleNumber = 11,
                    ModuleName = "KPIs y Métricas",
                    Status = (bool)kpis["OnTrack"] ? "Healthy" : "Warning",
                    Score = (int)kpis["HealthScore"],
                    Recommendations = GenerateModule11Recommendations(kpis),
                    Metrics = kpis
                });

                Log.Information("Analyzed {Count} Wealth OS modules", results.Count);
                return results;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error analyzing Wealth OS modules");
                return GetDefaultModuleResults();
            }
        }

        /// <summary>
        /// Calcula métricas avanzadas basadas en el historial mensual.
        /// </summary>
        public FinancialMetrics CalculateAdvancedMetrics(List<MonthlyRecord> history)
        {
            if (history == null || history.Count == 0)
                return new FinancialMetrics { HealthScore = 0 };

            var avgSavingsRate = history.Average(m => m.Income > 0 ? (m.Savings / m.Income) * 100 : 0);
            var debtToIncome = 0m; // Se calculará con datos de deuda si están disponibles
            
            // Calcular tendencia (últimos 3 meses vs 3 meses anteriores)
            var recent3 = history.TakeLast(3).Average(m => m.Savings);
            var previous3 = history.Count > 6 ? history.Skip(history.Count - 6).Take(3).Average(m => m.Savings) : recent3;
            var trendPercentage = previous3 != 0 ? ((recent3 - previous3) / Math.Abs(previous3)) * 100 : 0;

            // Generar alertas basadas en patrones
            var alerts = GenerateRiskAlerts(history, (double)avgSavingsRate);

            // Calcular Health Score basado en múltiples factores
            var healthScore = CalculateContextHealthScore(history, (double)avgSavingsRate, alerts);

            return new FinancialMetrics
            {
                AverageSavingsRate = (decimal)avgSavingsRate,
                DebtToIncomeRatio = (double)debtToIncome,
                SavingsTrendPercentage = (double)trendPercentage,
                RiskAlerts = alerts,
                HealthScore = healthScore,
                TotalIncomeYTD = history.Sum(m => m.Income),
                TotalExpensesYTD = history.Sum(m => m.Expenses),
                TotalSavingsYTD = history.Sum(m => m.Savings),
                BestMonth = history.OrderByDescending(m => m.Savings).FirstOrDefault() != null ? $"{history.OrderByDescending(m => m.Savings).FirstOrDefault()?.Year}-{history.OrderByDescending(m => m.Savings).FirstOrDefault()?.Month:D2}" : "N/A",
                WorstMonth = history.OrderBy(m => m.Savings).FirstOrDefault() != null ? $"{history.OrderBy(m => m.Savings).FirstOrDefault()?.Year}-{history.OrderBy(m => m.Savings).FirstOrDefault()?.Month:D2}" : "N/A",
                ConsistencyScore = CalculateConsistencyScore(history)
            };
        }

        /// <summary>
        /// Genera un resumen textual del contexto financiero.
        /// </summary>
        public string GenerateContextSummary(FinancialContext context)
        {
            if (context?.MonthlyHistory == null || context.MonthlyHistory.Count == 0)
                return "⚠️ No hay datos financieros históricos disponibles.";

            var sb = new System.Text.StringBuilder();
            
            sb.AppendLine("╔════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║     FINANCIAL CONTEXT - Wealth OS Integration Report       ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════╝");
            sb.AppendLine();
            
            // Resumen Ejecutivo
            sb.AppendLine("📊 RESUMEN EJECUTIVO");
            sb.AppendLine($"   Período Analizado: {context.AnalysisPeriod?.StartDate:yyyy-MM-dd} a {context.AnalysisPeriod?.EndDate:yyyy-MM-dd}");
            sb.AppendLine($"   Meses de Historial: {context.MonthlyHistory.Count}");
            sb.AppendLine($"   Health Score: {context.Metrics?.HealthScore}/100");
            sb.AppendLine($"   Tasa de Ahorro Promedio: {context.Metrics?.AverageSavingsRate:F1}%");
            sb.AppendLine($"   Tendencia: {(context.Metrics?.SavingsTrendPercentage > 0 ? "📈" : "📉")} {context.Metrics?.SavingsTrendPercentage:F1}%");
            sb.AppendLine();
            
            // Módulos Analizados
            if (context.ModuleResults?.Any() == true)
            {
                sb.AppendLine("🧩 MÓDULOS WEALTH OS ANALIZADOS");
                foreach (var module in context.ModuleResults.OrderBy(m => m.ModuleNumber))
                {
                    var icon = module.Status switch
                    {
                        "Healthy" => "✅",
                        "Warning" => "⚠️",
                        "Critical" => "🔴",
                        _ => "⏳"
                    };
                    sb.AppendLine($"   {icon} Módulo {module.ModuleNumber}: {module.ModuleName} - Score: {module.Score}/100");
                }
                sb.AppendLine();
            }
            
            // Ideas de Negocio
            if (context.BusinessIdeas?.Any() == true)
            {
                sb.AppendLine("💡 IDEAS DE NEGOCIO EVALUADAS (Módulo 6)");
                foreach (var idea in context.BusinessIdeas.Take(5))
                {
                    sb.AppendLine($"   • {idea.Name} - {idea.Status} - {idea.PotentialRoi:F1}% ROI");
                }
                sb.AppendLine();
            }
            
            // Alertas
            if (context.Metrics?.RiskAlerts?.Any() == true)
            {
                sb.AppendLine("🚨 ALERTAS ACTIVAS");
                foreach (var alert in context.Metrics.RiskAlerts)
                {
                    sb.AppendLine($"   • {alert}");
                }
                sb.AppendLine();
            }
            
            sb.AppendLine($"📅 Última Actualización: {context.LastUpdated:yyyy-MM-dd HH:mm}");
            
            return sb.ToString();
        }

        #region Helper Methods

        private async Task<List<MonthlyRecord>> BuildMonthlyHistoryAsync(int months)
        {
            var cashFlow = await _financialDataService.GetCashFlowAnalysisAsync(months);
            
            var now = DateTime.Now;
            return cashFlow.MonthlyData.Select((m, index) => new MonthlyRecord
            {
                Year = m.Year > 0 ? m.Year : now.Year,
                Month = m.Month > 0 ? m.Month : now.Month,
                Income = (decimal)m.Income,
                Expenses = (decimal)m.Expenses,
                Savings = (decimal)(m.Income - m.Expenses),
                SavingsRate = m.Income > 0 ? (decimal)((m.Income - m.Expenses) / m.Income * 100) : 0,
                TransactionCount = 0 // Se puede agregar si se tiene el dato
            }).ToList();
        }

        private async Task<List<BusinessIdea>> LoadBusinessIdeasAsync()
        {
            // Por ahora retornar lista vacía - se implementará persistencia
            // Las ideas se pueden cargar desde configuración o base de datos
            return new List<BusinessIdea>();
        }

        private List<ReferentInsight> GenerateReferentInsights(FinancialMetrics metrics)
        {
            var insights = new List<ReferentInsight>();

            if (metrics.AverageSavingsRate >= 50)
            {
                insights.Add(new ReferentInsight
                {
                    ReferentName = "Vicki Robin & Mr. Money Mustache",
                    CorePrinciple = "Tasa de ahorro >50% para FIRE",
                    ActionableAdvice = "¡Excelente! Mantén esta tasa de ahorro para alcanzar la independencia financiera.",
                    RelevanceScore = 95
                });
            }

            if (metrics.RiskAlerts?.Any(a => a.Contains("Deuda")) == true)
            {
                insights.Add(new ReferentInsight
                {
                    ReferentName = "Robert Kiyosaki",
                    CorePrinciple = "Compra activos, no pasivos",
                    ActionableAdvice = "Prioriza eliminar deuda de alto interés antes de invertir en activos.",
                    RelevanceScore = 90
                });
            }

            insights.Add(new ReferentInsight
            {
                ReferentName = "Benjamin Graham",
                CorePrinciple = "Margen de seguridad ≥30%",
                ActionableAdvice = "Mantén un fondo de emergencia de al menos 6 meses de gastos.",
                RelevanceScore = 85
            });

            return insights;
        }

        private List<string> GenerateRiskAlerts(List<MonthlyRecord> history, double avgSavingsRate)
        {
            var alerts = new List<string>();

            if (avgSavingsRate < 20)
                alerts.Add("🔴 Tasa de ahorro crítica (<20%). Objetivo FIRE: 50%");
            else if (avgSavingsRate < 30)
                alerts.Add("⚠️ Tasa de ahorro baja. Incrementa a 30%+ para estabilidad");

            var negativeMonths = history.Count(m => m.Savings < 0);
            if (negativeMonths > 0)
                alerts.Add($"⚠️ {negativeMonths} mes(es) con déficit de ahorro");

            if (history.Count >= 3)
            {
                var recentTrend = history.TakeLast(3).Average(m => m.Savings);
                var olderTrend = history.Take(3).Average(m => m.Savings);
                if (recentTrend < olderTrend * 0.8m)
                    alerts.Add("📉 Tendencia de ahorro decreciente - revisar gastos");
            }

            return alerts;
        }

        private int CalculateContextHealthScore(List<MonthlyRecord> history, double avgSavingsRate, List<string> alerts)
        {
            int score = 0;

            // Puntuación por tasa de ahorro
            if (avgSavingsRate > 0) score += 10;
            if (avgSavingsRate >= 10) score += 10;
            if (avgSavingsRate >= 20) score += 15;
            if (avgSavingsRate >= 30) score += 15;
            if (avgSavingsRate >= 50) score += 25;

            // Puntuación por consistencia (meses con ahorro positivo)
            var positiveMonths = history.Count(m => m.Savings > 0);
            var consistency = history.Count > 0 ? (double)positiveMonths / history.Count : 0;
            score += (int)(consistency * 25);

            // Penalización por alertas críticas
            var criticalAlerts = alerts.Count(a => a.Contains("🔴"));
            score -= criticalAlerts * 15;

            return Math.Max(0, Math.Min(100, score));
        }

        private double CalculateConsistencyScore(List<MonthlyRecord> history)
        {
            if (history.Count < 2) return 0;

            var savingsRates = history.Select(m => m.Income > 0 ? (double)((m.Savings / m.Income) * 100) : 0).ToList();
            var avg = savingsRates.Average();
            var variance = savingsRates.Sum(r => Math.Pow(r - avg, 2)) / savingsRates.Count;
            var stdDev = Math.Sqrt(variance);

            // Score inverso a la desviación estándar (menos volatilidad = mejor)
            return Math.Max(0, 100 - stdDev * 2);
        }

        private List<string> GenerateModule1Recommendations(FinancialHealthReport health)
        {
            var recs = new List<string>();
            if (health.HealthScore < 40) recs.Add("Realizar diagnóstico financiero completo");
            if (health.DebtToAssetRatio > 0.4) recs.Add("Reducir ratio deuda/patrimonio. Objetivo: <0.4");
            if (health.NetWorth < 0) recs.Add("Priorizar eliminar deuda antes de invertir");
            return recs;
        }

        private List<string> GenerateModule2Recommendations(CashFlowAnalysis cashFlow)
        {
            var recs = new List<string>();
            if (cashFlow.AverageSavingsRate < 20) recs.Add("Incrementar tasa de ahorro al 20% mínimo");
            if (cashFlow.AverageSavingsRate < 50) recs.Add("Objetivo FIRE: Alcanzar 50% de tasa de ahorro");
            if (cashFlow.TrendDirection == "Declinando") recs.Add("Tendencia negativa: revisar gastos del último trimestre");
            return recs;
        }

        private List<string> GenerateModule5Recommendations(FireProgressReport fire)
        {
            var recs = new List<string>();
            if (!fire.OnTrack) recs.Add("Aumentar ahorro mensual o reducir gastos para estar en camino al FIRE");
            if (fire.YearsToFire > 30) recs.Add("A ritmo actual, FIRE tomará más de 30 años");
            if (fire.ProgressPercentage < 10) recs.Add("En etapa inicial: enfocarse en acumulación agresiva");
            return recs;
        }

        private List<string> GenerateModule9Recommendations(double emergencyMonths)
        {
            var recs = new List<string>();
            if (emergencyMonths < 3) recs.Add("🔴 Crítico: Fondo de emergencia <3 meses");
            else if (emergencyMonths < 6) recs.Add("⚠️ Fondo de emergencia insuficiente. Objetivo: 6 meses");
            else if (emergencyMonths < 12) recs.Add("Mejorar fondo de emergencia a 12 meses para máxima resiliencia");
            else recs.Add("✅ Excelente resiliencia financiera");
            return recs;
        }

        private List<string> GenerateModule11Recommendations(Dictionary<string, object> kpis)
        {
            var recs = new List<string>();
            var onTrack = (bool)kpis.GetValueOrDefault("OnTrack", false);
            if (!onTrack) recs.Add("Revisar KPIs mensuales y ajustar estrategia");
            recs.Add("Programar revisión cuatrimestral de portafolio");
            return recs;
        }

        private FinancialContext GetDefaultContext()
        {
            return new FinancialContext
            {
                MonthlyHistory = new List<MonthlyRecord>(),
                BusinessIdeas = new List<BusinessIdea>(),
                Metrics = new FinancialMetrics { HealthScore = 0 },
                ModuleResults = GetDefaultModuleResults(),
                LastUpdated = DateTime.Now
            };
        }

        private List<ModuleResult> GetDefaultModuleResults()
        {
            return new List<ModuleResult>
            {
                new ModuleResult { ModuleNumber = 1, ModuleName = "Diagnóstico Inicial", Status = "Pending", Score = 0 },
                new ModuleResult { ModuleNumber = 2, ModuleName = "Cash Flow", Status = "Pending", Score = 0 },
                new ModuleResult { ModuleNumber = 5, ModuleName = "Estrategias FIRE", Status = "Pending", Score = 0 },
                new ModuleResult { ModuleNumber = 9, ModuleName = "Resiliencia", Status = "Pending", Score = 0 },
                new ModuleResult { ModuleNumber = 11, ModuleName = "KPIs", Status = "Pending", Score = 0 }
            };
        }

        #endregion
    }
}
