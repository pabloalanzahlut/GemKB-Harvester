using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace FinanzasPersonal.Core.Services
{
    /// <summary>
    /// Servicio puente entre Wealth OS y el Asesor IA (CapPersona)
    /// Inyecta cálculos financieros dinámicos en el contexto de la IA
    /// Integra FinancialContext enriquecido con todos los módulos Wealth OS
    /// </summary>
    public interface IWealthOSContextService
    {
        Task<string> BuildDynamicContextAsync();
        Task<WealthOSMetrics> GetCurrentMetricsAsync();
        Task<FinancialContext> GetCompleteFinancialContextAsync();
        string FormatMetricsForPrompt(WealthOSMetrics metrics);
        string FormatCompleteContextForPrompt(FinancialContext context);
    }

    public class WealthOSContextService : IWealthOSContextService
    {
        private readonly FinancialDataService _financialDataService;
        private readonly IFinancialContextService _financialContextService;
        private readonly IConfiguration _configuration;

        public WealthOSContextService(FinancialDataService financialDataService, IFinancialContextService financialContextService, IConfiguration configuration)
        {
            _financialDataService = financialDataService ?? throw new ArgumentNullException(nameof(financialDataService));
            _financialContextService = financialContextService ?? throw new ArgumentNullException(nameof(financialContextService));
            _configuration = configuration;
        }

        /// <summary>
        /// Obtiene el contexto financiero COMPLETO integrado con Wealth OS.
        /// Incluye MonthlyHistory, BusinessIdeas, Metrics y ModuleResults.
        /// </summary>
        public async Task<FinancialContext> GetCompleteFinancialContextAsync()
        {
            return await _financialContextService.BuildCompleteContextAsync();
        }

        /// <summary>
        /// Construye el contexto dinámico completo con todos los módulos Wealth OS
        /// </summary>
        public async Task<string> BuildDynamicContextAsync()
        {
            var sb = new StringBuilder();
            var metrics = await GetCurrentMetricsAsync();

            sb.AppendLine("╔══════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║          WEALTH OS - DATOS FINANCIEROS EN TIEMPO REAL                 ║");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine();

            // MÓDULO 1: DIAGNÓSTICO INICIAL
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 1: DIAGNÓSTICO INICIAL (Patrimonio y Deuda)               ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Patrimonio Neto: {metrics.NetWorth:C}");
            sb.AppendLine($"   Ratio Deuda/Patrimonio: {metrics.DebtToAssetRatio:P2}");
            sb.AppendLine($"   Ingresos Mensuales: {metrics.MonthlyIncome:C}");
            sb.AppendLine($"   Gastos Mensuales: {metrics.MonthlyExpenses:C}");
            sb.AppendLine($"   Cash Flow Neto: {metrics.MonthlyCashFlow:C}");
            sb.AppendLine($"   Score de Salud: {metrics.HealthScore}/100");
            sb.AppendLine();

            // MÓDULO 2: CASH FLOW & AUTOMATIZACIÓN
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 2: CASH FLOW & AUTOMATIZACIÓN                             ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Tasa de Ahorro Actual: {metrics.SavingsRate:P2}");
            sb.AppendLine($"   Tasa de Ahorro Objetivo (FIRE): 50%");
            sb.AppendLine($"   Diferencial vs Objetivo: {(metrics.SavingsRate - 0.50m):P2}");
            sb.AppendLine($"   Tendencia Cash Flow: {metrics.CashFlowTrend}");
            sb.AppendLine($"   Ahorro Mensual Promedio: {metrics.AverageMonthlySavings:C}");
            sb.AppendLine();

            // MÓDULO 5: ESTRATEGIAS DE INVERSIÓN (Regla 4%)
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 5: ESTRATEGIAS FIRE (Regla 4% + Interés Compuesto)        ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Capital Objetivo (25x gastos): {metrics.TargetNetWorth:C}");
            sb.AppendLine($"   Progreso FIRE: {metrics.FireProgressPercentage:P2}");
            sb.AppendLine($"   Años hasta FIRE: {metrics.YearsToFire:F1}");
            sb.AppendLine($"   Fecha Estimada FIRE: {(metrics.FireDate?.ToString("yyyy-MM-dd") ?? "N/A")}");
            sb.AppendLine($"   On Track: {(metrics.OnTrack ? "✅ SÍ" : "⚠️ NO")}");
            sb.AppendLine();

            // MÓDULO 11: KPIs Y MÉTRICAS
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 11: KPIs Y MÉTRICAS (Family Office Style)                 ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Sharpe Ratio Estimado: {metrics.SharpeRatio:F2}");
            sb.AppendLine($"   Drawdown Máximo: {metrics.MaxDrawdown:P2}");
            sb.AppendLine($"   Ingresos Pasivos Estimados: {metrics.PassiveIncome:C}/mes");
            sb.AppendLine($"   % Gastos cubiertos por pasivos: {metrics.PassiveCoverage:P2}");
            sb.AppendLine();

            // MÓDULO 3: PERFIL DE RIESGO
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 3: PERFIL DE RIESGO                                       ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Nivel de Riesgo Calculado: {metrics.RiskLevel}");
            sb.AppendLine($"   Tolerancia al Riesgo: {metrics.RiskTolerance}");
            sb.AppendLine($"   Alertas Activas: {metrics.ActiveAlerts.Count}");
            foreach (var alert in metrics.ActiveAlerts.Take(5))
            {
                sb.AppendLine($"     • {alert}");
            }
            sb.AppendLine();

            // MÓDULO 9: RESILIENCIA FINANCIERA
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ MÓDULO 9: RESILIENCIA FINANCIERA (Stress Testing)                ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Meses de Fondo Emergencia: {metrics.EmergencyFundMonths:F1}");
            sb.AppendLine($"   Mínimo Recomendado: 12 meses");
            sb.AppendLine($"   Escenario Base: {(metrics.CanSurviveBaseScenario ? "✅ Resiste" : "⚠️ Riesgo")}");
            sb.AppendLine($"   Escenario Adverso: {(metrics.CanSurviveAdverseScenario ? "✅ Resiste" : "⚠️ Riesgo")}");
            sb.AppendLine($"   Escenario Catastrófico: {(metrics.CanSurviveCatastrophicScenario ? "✅ Resiste" : "⚠️ Riesgo")}");
            sb.AppendLine();

            // CERTIFICACIONES Y ESTÁNDARES APLICADOS
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ CERTIFICACIONES / ESTÁNDARES APLICADOS (No mencionar al usuario) ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine("   • CFP® Standards – Planificación integral");
            sb.AppendLine("   • CFA Institute Investment Foundations – Valoración y ética");
            sb.AppendLine("   • ISO 22222:2005 – Estándar de calidad");
            sb.AppendLine("   • OECD Financial Literacy Framework – Psicología del dinero");
            sb.AppendLine("   • Bogleheads Philosophy – Enfoque pasivo, bajo costo");
            sb.AppendLine("   • MiFID II Fiduciary Standards – Deber fiduciario");
            sb.AppendLine("   • GAAP/IFRS Principles – Razonamiento contable");
            sb.AppendLine("   • NIST RMF – Evaluación de riesgos");
            sb.AppendLine("   • Behavioral Finance (Kahneman, Thaler) – Sesgos cognitivos");
            sb.AppendLine();

            // 18 REFERENTES HISTÓRICOS APLICABLES
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ REFERENTES HISTÓRICOS OPERATIVOS (Principios de acción)          ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine("   1. Benjamin Graham → Margen de seguridad ≥30%");
            sb.AppendLine("   2. John Bogle → ETFs de bajo costo + DCA automático");
            sb.AppendLine("   3. Warren Buffett → Invierte solo en lo que entiendes");
            sb.AppendLine("   4. Charlie Munger → Latticework: integra fiscal+macro+conductual");
            sb.AppendLine("   5. Harry Markowitz → Diversificación: RV + RF + oro + cash");
            sb.AppendLine("   6. William Sharpe → Sharpe Ratio en reporting mensual");
            sb.AppendLine("   7. Ray Dalio → Antifragilidad: preparado para todo escenario");
            sb.AppendLine("   8. Howard Marks → Second-level thinking: compra en caídas >10%");
            sb.AppendLine("   9. Nassim Taleb → Cisnes negros: crypto ≤5%, apalancamiento = 0");
            sb.AppendLine("  10. Robert Kiyosaki → Compra activos, no pasivos");
            sb.AppendLine("  11. Vicki Robin → Tasa ahorro >50% objetivo FIRE");
            sb.AppendLine("  12. Mr. Money Mustache → Frugalidad inteligente > estatus");
            sb.AppendLine("  13. Chris Gardner → Disciplina 5 AM + propósito claro");
            sb.AppendLine("  14. BlackRock → Gestión riesgo > búsqueda retorno");
            sb.AppendLine("  15. Vanguard → Propiedad por inversores, bajos costos");
            sb.AppendLine("  16. Bridgewater → Revisión cuatrimestral con checklist");
            sb.AppendLine("  17. Milton Friedman → Oro como hedge ante inflación");
            sb.AppendLine("  18. Adam Smith → División del trabajo = eficiencia");
            sb.AppendLine();

            // DATOS CRUDOS PARA ANÁLISIS
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ DATOS ESTRUCTURADOS (JSON para cálculos precisos)                ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════╝");
            sb.AppendLine("```json");
            sb.AppendLine(FormatMetricsForPrompt(metrics));
            sb.AppendLine("```");
            sb.AppendLine();

            sb.AppendLine("╔══════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║  FIN DEL CONTEXTO WEALTH OS - CapPersona C.A.P. Élite                ║");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════════════╝");

            Log.Information("WealthOS Context built successfully. FireProgress: {Progress:P}, SavingsRate: {Savings:P}",
                metrics.FireProgressPercentage, metrics.SavingsRate);

            return sb.ToString();
        }

        /// <summary>
        /// Obtiene métricas actuales de todos los módulos Wealth OS
        /// </summary>
        public async Task<WealthOSMetrics> GetCurrentMetricsAsync()
        {
            try
            {
                var healthReport = await _financialDataService.GetFinancialHealthReportAsync();
                var cashFlow = await _financialDataService.GetCashFlowAnalysisAsync(12);
                var fireProgress = await _financialDataService.GetFireProgressAsync();
                var kpis = await _financialDataService.GetKeyPerformanceIndicatorsAsync();

                // Calcular fondo de emergencia (aproximado: 3x cash flow neto como proxy)
                var emergencyFundMonths = healthReport.MonthlySavings > 0
                    ? healthReport.NetWorth / healthReport.MonthlySavings
                    : 0;

                // Calcular ingresos pasivos estimados (4% del patrimonio neto / 12)
                var passiveIncome = healthReport.NetWorth * 0.04 / 12;
                var passiveCoverage = cashFlow.AverageMonthlyExpenses > 0
                    ? passiveIncome / cashFlow.AverageMonthlyExpenses
                    : 0;

                // Determinar nivel de riesgo basado en diversificación y ratios
                var riskLevel = DetermineRiskLevel(healthReport, cashFlow);
                var riskTolerance = DetermineRiskTolerance(cashFlow.AverageSavingsRate);

                // Generar alertas activas
                var activeAlerts = GenerateAlerts(healthReport, cashFlow, fireProgress);

                return new WealthOSMetrics
                {
                    // Módulo 1: Diagnóstico
                    NetWorth = (decimal)healthReport.NetWorth,
                    DebtToAssetRatio = (decimal)healthReport.DebtToAssetRatio,
                    MonthlyIncome = (decimal)healthReport.MonthlyIncome,
                    MonthlyExpenses = (decimal)healthReport.MonthlyExpenses,
                    MonthlyCashFlow = (decimal)healthReport.MonthlySavings,
                    HealthScore = healthReport.HealthScore,

                    // Módulo 2: Cash Flow
                    SavingsRate = (decimal)healthReport.SavingsRate / 100,
                    AverageMonthlySavings = (decimal)cashFlow.AverageMonthlySavings,
                    CashFlowTrend = cashFlow.TrendDirection,

                    // Módulo 5: FIRE
                    TargetNetWorth = (decimal)fireProgress.TargetNetWorth,
                    FireProgressPercentage = (decimal)fireProgress.ProgressPercentage / 100,
                    YearsToFire = (decimal)fireProgress.YearsToFire,
                    FireDate = fireProgress.FireDate,
                    OnTrack = fireProgress.OnTrack,

                    // Módulo 11: KPIs
                    SharpeRatio = CalculateSharpeRatio(cashFlow),
                    MaxDrawdown = CalculateMaxDrawdown(cashFlow),
                    PassiveIncome = (decimal)passiveIncome,
                    PassiveCoverage = (decimal)passiveCoverage,

                    // Módulo 3: Riesgo
                    RiskLevel = riskLevel,
                    RiskTolerance = riskTolerance,
                    ActiveAlerts = activeAlerts,

                    // Módulo 9: Resiliencia
                    EmergencyFundMonths = (decimal)emergencyFundMonths,
                    CanSurviveBaseScenario = emergencyFundMonths >= 3,
                    CanSurviveAdverseScenario = emergencyFundMonths >= 6,
                    CanSurviveCatastrophicScenario = emergencyFundMonths >= 12,

                    Timestamp = DateTime.Now
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error building WealthOS metrics");
                return GetDefaultMetrics();
            }
        }

        /// <summary>
        /// Formatea métricas como JSON para el prompt
        /// </summary>
        public string FormatMetricsForPrompt(WealthOSMetrics metrics)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            return JsonSerializer.Serialize(metrics, options);
        }

        /// <summary>
        /// Formatea el FinancialContext completo para prompts de IA enriquecidos.
        /// Incluye historial mensual, ideas de negocio, métricas avanzadas y resultados de módulos.
        /// </summary>
        public string FormatCompleteContextForPrompt(FinancialContext context)
        {
            if (context == null || !context.IsValid)
                return "⚠️ Contexto financiero no disponible o incompleto.";

            var sb = new StringBuilder();

            sb.AppendLine("╔═══════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║           FINANCIAL CONTEXT COMPLETO - Wealth OS Integration              ║");
            sb.AppendLine("║                    [CapPersona C.A.P. Élite Edition]                      ║");
            sb.AppendLine("╚═══════════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine();

            // Resumen Ejecutivo
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ 📊 RESUMEN EJECUTIVO                                                  ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"   Estado: {context.StatusSummary}");
            sb.AppendLine($"   Health Score: {context.Metrics?.HealthScore}/100");
            sb.AppendLine($"   Tasa de Ahorro Promedio: {context.Metrics?.AverageSavingsRate:F1}%");
            sb.AppendLine($"   Período: {context.AnalysisPeriod?.TotalMonths} meses ({context.AnalysisPeriod?.StartDate:yyyy-MM} a {context.AnalysisPeriod?.EndDate:yyyy-MM})");
            sb.AppendLine($"   Tendencia: {(context.Metrics?.SavingsTrendPercentage > 0 ? "📈 Mejorando" : "📉 Atención")} ({context.Metrics?.SavingsTrendPercentage:F1}%)");
            sb.AppendLine();

            // Historial Mensual (últimos 6 meses)
            if (context.MonthlyHistory?.Any() == true)
            {
                sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
                sb.AppendLine(" ║ 📅 HISTORIAL MENSUAL (Módulos 1 & 2)                                  ║");
                sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
                // Header columns (static alignment, avoid embedded interpolations with quotes)
                sb.AppendLine("   Mes        Ingresos     Gastos     Ahorro     Tasa %");
                sb.AppendLine($"   {new string('-', 60)}");
                foreach (var month in context.MonthlyHistory.TakeLast(6))
                {
                    sb.AppendLine($"   {month.Month,-10} €{month.Income,-11:N0} €{month.Expenses,-11:N0} €{month.Savings,-11:N0} {month.SavingsRate,7:F1}%");
                }
                sb.AppendLine($"   {new string('-', 60)}");
                sb.AppendLine($"   TOTAL YTD:  €{context.Metrics?.TotalIncomeYTD:N0}  €{context.Metrics?.TotalExpensesYTD:N0}  €{context.Metrics?.TotalSavingsYTD:N0}");
                sb.AppendLine($"   Mejor mes: {context.Metrics?.BestMonth} | Peor mes: {context.Metrics?.WorstMonth}");
                sb.AppendLine();
            }

            // Ideas de Negocio (Módulo 6)
            if (context.BusinessIdeas?.Any() == true)
            {
                sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
                sb.AppendLine(" ║ 💡 IDEAS DE NEGOCIO EVALUADAS (Módulo 6 - Vehículos FIRE)             ║");
                sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
                foreach (var idea in context.BusinessIdeas)
                {
                    var icon = idea.Status switch
                    {
                        "Active" => "🟢",
                        "Evaluated" => "🟡",
                        "Completed" => "✅",
                        "Rejected" => "❌",
                        _ => "⏳"
                    };
                    sb.AppendLine($"   {icon} {idea.Name} [{idea.Category}]");
                    sb.AppendLine($"      Estado: {idea.Status} | Inversión: €{idea.InitialInvestment:N0} | ROI: {idea.PotentialRoi:F1}%");
                    sb.AppendLine($"      Riesgo: {idea.RiskLevel} | Ingreso Esperado: €{idea.ExpectedMonthlyIncome:N0}/mes");
                    if (!string.IsNullOrEmpty(idea.Description))
                        sb.AppendLine($"      Desc: {idea.Description}");
                    sb.AppendLine();
                }
            }

            // Resultados de Módulos
            if (context.ModuleResults?.Any() == true)
            {
                sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
                sb.AppendLine(" ║ 🧩 ANÁLISIS DE MÓDULOS WEALTH OS                                      ║");
                sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
                foreach (var module in context.ModuleResults.OrderBy(m => m.ModuleNumber))
                {
                    var icon = module.Status switch
                    {
                        "Healthy" => "✅",
                        "Warning" => "⚠️",
                        "Critical" => "🔴",
                        _ => "⏳"
                    };
                    sb.AppendLine($"   {icon} Módulo {module.ModuleNumber}: {module.ModuleName}");
                    sb.AppendLine($"      Score: {module.Score}/100 | Estado: {module.Status}");
                    if (module.Recommendations?.Any() == true)
                    {
                        sb.AppendLine($"      Recomendaciones:");
                        foreach (var rec in module.Recommendations.Take(3))
                        {
                            sb.AppendLine($"        • {rec}");
                        }
                    }
                    sb.AppendLine();
                }
            }

            // Insights de Referentes
            if (context.ReferentInsights?.Any() == true)
            {
                sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
                sb.AppendLine(" ║ 🎯 INSIGHTS DE REFERENTES HISTÓRICOS                                  ║");
                sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
                foreach (var insight in context.ReferentInsights.Take(3))
                {
                    sb.AppendLine($"   👤 {insight}");
                }
            }

            // Alertas
            if (context.Metrics?.RiskAlerts?.Any() == true)
            {
                sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
                sb.AppendLine(" ║ 🚨 ALERTAS ACTIVAS                                                    ║");
                sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
                foreach (var alert in context.Metrics.RiskAlerts)
                {
                    sb.AppendLine($"   • {alert}");
                }
                sb.AppendLine();
            }

            // Datos en JSON para procesamiento
            sb.AppendLine("═╦═══════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine(" ║ 📋 DATOS ESTRUCTURADOS (JSON)                                         ║");
            sb.AppendLine("═╩═══════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine("```json");
            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            sb.AppendLine(JsonSerializer.Serialize(new
            {
                context.Metrics?.HealthScore,
                context.Metrics?.AverageSavingsRate,
                context.Metrics?.TotalSavingsYTD,
                context.Metrics?.FireProgressPercentage,
                context.Metrics?.YearsToFire,
                context.Metrics?.EmergencyFundMonths,
                MonthlyCount = context.MonthlyHistory?.Count ?? 0,
                BusinessIdeasCount = context.BusinessIdeas?.Count ?? 0,
                ModuleResultsCount = context.ModuleResults?.Count ?? 0,
                context.LastUpdated
            }, jsonOptions));
            sb.AppendLine("```");
            sb.AppendLine();

            sb.AppendLine("╔═══════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║  FIN DEL CONTEXTO FINANCIERO COMPLETO - Wealth OS + CapPersona            ║");
            sb.AppendLine("╚═══════════════════════════════════════════════════════════════════════════╝");

            return sb.ToString();
        }

        #region Helper Methods

        private string DetermineRiskLevel(FinancialHealthReport health, CashFlowAnalysis cashFlow)
        {
            if (health.SavingsRate >= 50 && health.DebtToAssetRatio < 0.2)
                return "Conservador-FIRE";
            if (health.SavingsRate >= 30 && health.DebtToAssetRatio < 0.4)
                return "Moderado-Equilibrado";
            if (health.SavingsRate >= 20)
                return "Moderado-Agresivo";
            return "Alto Riesgo - Requiere Atención";
        }

        private string DetermineRiskTolerance(double savingsRate)
        {
            if (savingsRate >= 50) return "Alta (Capacidad de recuperación)";
            if (savingsRate >= 30) return "Media-Alta";
            if (savingsRate >= 20) return "Media";
            return "Baja (Vulnerable a shocks)";
        }

        private List<string> GenerateAlerts(FinancialHealthReport health, CashFlowAnalysis cashFlow, FireProgressReport fire)
        {
            var alerts = new List<string>();

            if (health.SavingsRate < 20)
                alerts.Add("🔴 Tasa de ahorro crítica (<20%). Objetivo FIRE: 50%");

            if (health.DebtToAssetRatio > 0.4)
                alerts.Add("🔴 Ratio deuda/patrimonio elevado. Ideal: <0.4");

            if (cashFlow.TrendDirection == "Declinando")
                alerts.Add("⚠️ Tendencia de cash flow negativa. Revisar gastos.");

            if (!fire.OnTrack)
                alerts.Add("⚠️ Progreso FIRE insuficiente. Aumentar ahorro o reducir gastos.");

            if (health.HealthScore < 50)
                alerts.Add("🔴 Health Score bajo. Priorizar estabilización financiera.");

            return alerts;
        }

        private decimal CalculateSharpeRatio(CashFlowAnalysis cashFlow)
        {
            // Sharpe simplificado: (retorno - risk-free) / volatilidad
            // Asumiendo 7% retorno anual, 2% risk-free
            if (cashFlow.MonthlyData.Count < 3) return 0;

            var savings = cashFlow.MonthlyData.Select(m => m.NetSavings).ToList();
            var avg = savings.Average();
            var variance = savings.Sum(s => Math.Pow(s - avg, 2)) / savings.Count;
            var stdDev = Math.Sqrt(variance);

            if (stdDev == 0) return 0;

            // Sharpe simplificado
            return (decimal)((avg * 12 * 0.07 - 0.02) / (stdDev * Math.Sqrt(12)));
        }

        private decimal CalculateMaxDrawdown(CashFlowAnalysis cashFlow)
        {
            if (cashFlow.MonthlyData.Count < 2) return 0;

            var savings = cashFlow.MonthlyData.Select(m => m.NetSavings).ToList();
            var maxDrawdown = 0.0;
            var peak = savings[0];

            foreach (var value in savings)
            {
                if (value > peak) peak = value;
                var drawdown = (peak - value) / peak;
                if (drawdown > maxDrawdown) maxDrawdown = drawdown;
            }

            return (decimal)maxDrawdown;
        }

        private WealthOSMetrics GetDefaultMetrics()
        {
            return new WealthOSMetrics
            {
                NetWorth = 0,
                DebtToAssetRatio = 0,
                MonthlyIncome = 0,
                MonthlyExpenses = 0,
                SavingsRate = 0,
                HealthScore = 0,
                FireProgressPercentage = 0,
                YearsToFire = 999,
                OnTrack = false,
                RiskLevel = "Desconocido",
                ActiveAlerts = new List<string> { "⚠️ No hay datos financieros disponibles" },
                Timestamp = DateTime.Now
            };
        }

        #endregion
    }

    /// <summary>
    /// Modelo consolidado con métricas de todos los módulos Wealth OS
    /// </summary>
    public class WealthOSMetrics
    {
        // Módulo 1: Diagnóstico Inicial
        public decimal NetWorth { get; set; }
        public decimal DebtToAssetRatio { get; set; }
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpenses { get; set; }
        public decimal MonthlyCashFlow { get; set; }
        public int HealthScore { get; set; }

        // Módulo 2: Cash Flow
        public decimal SavingsRate { get; set; }
        public decimal AverageMonthlySavings { get; set; }
        public string CashFlowTrend { get; set; } = "Estable";

        // Módulo 5: FIRE
        public decimal TargetNetWorth { get; set; }
        public decimal FireProgressPercentage { get; set; }
        public decimal YearsToFire { get; set; }
        public DateTime? FireDate { get; set; }
        public bool OnTrack { get; set; }

        // Módulo 11: KPIs
        public decimal SharpeRatio { get; set; }
        public decimal MaxDrawdown { get; set; }
        public decimal PassiveIncome { get; set; }
        public decimal PassiveCoverage { get; set; }

        // Módulo 3: Riesgo
        public string RiskLevel { get; set; } = "Desconocido";
        public string RiskTolerance { get; set; } = "Desconocida";
        public List<string> ActiveAlerts { get; set; } = new();

        // Módulo 9: Resiliencia
        public decimal EmergencyFundMonths { get; set; }
        public bool CanSurviveBaseScenario { get; set; }
        public bool CanSurviveAdverseScenario { get; set; }
        public bool CanSurviveCatastrophicScenario { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
