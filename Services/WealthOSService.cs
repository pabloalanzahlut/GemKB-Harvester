using System;
using System.Collections.Generic;
using FinanzasPersonal.Models;
using System.Linq;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Servicio central del sistema Wealth OS.
    /// Provee análisis, sugerencias de modelos de negocio y métricas de módulos.
    /// </summary>
    public class WealthOSService : IWealthOSService
    {
        private readonly ITransactionService _dataService;
        private readonly IAssetAllocationService _assetService;
        private readonly ITaxOptimizationService _taxService;
        private readonly IStressTestService _stressService;
        private readonly IRiskAssessmentService _riskService;

        // Constructor para Dependency Injection
        public WealthOSService(
            ITransactionService dataService,
            IAssetAllocationService assetService,
            ITaxOptimizationService taxService,
            IStressTestService stressService,
            IRiskAssessmentService riskService)
        {
            _dataService = dataService;
            _assetService = assetService;
            _taxService = taxService;
            _stressService = stressService;
            _riskService = riskService;
        }

        // Constructor por defecto para compatibilidad
        public WealthOSService()
        {
            var dataService = new SqliteDataService();
            _dataService = dataService;
            _assetService = new AssetAllocationService(dataService);
            _taxService = new TaxOptimizationService(dataService, new FinancialDataService(dataService));
            _stressService = new StressTestService(new FinancialDataService(dataService));
            _riskService = new RiskAssessmentService(dataService);
        }

        /// <summary>
        /// Retorna templates de modelos de negocio preconfigurados y validados (Módulo 6).
        /// </summary>
        public List<BusinessModelSuggestion> GetBusinessModelTemplates()
        {
            return new List<BusinessModelSuggestion>
            {
                new BusinessModelSuggestion
                {
                    ModelName = "Amazon KDP (Kindle Direct Publishing)",
                    Category = "Digital / Publishing",
                    Complexity = "Low",
                    InitialInvestment = 0m, // Principalmente tiempo
                    PotentialRoi = 300m, // Márgenes altos por ser digital
                    RiskLevel = "Low",
                    EstimatedTimeCommitment = "5-10h/week",
                    Scalability = "High",
                    RequiredSkills = new List<string> { "Redacción/Edición", "Diseño Básico", "SEO (Keywords)", "Marketing Digital" },
                    Description = "Publicación de libros digitales (eBooks) y tapa blanda (Print on Demand). Genera regalías pasivas sin gestión de inventario ni envíos."
                },
                new BusinessModelSuggestion
                {
                    ModelName = "Dropshipping (E-commerce)",
                    Category = "Retail / Digital",
                    Complexity = "Medium",
                    InitialInvestment = 500m, // Shopify, Ads, Dominio
                    PotentialRoi = 150m,
                    RiskLevel = "Medium-High",
                    EstimatedTimeCommitment = "15-20h/week",
                    Scalability = "Exponential",
                    RequiredSkills = new List<string> { "Gestión de Tienda (Shopify)", "Facebook/TikTok Ads", "Atención al Cliente", "Análisis de Producto" },
                    Description = "Venta de productos físicos donde el proveedor envía directamente al cliente final. Requiere fuerte enfoque en marketing y control de márgenes."
                },
                new BusinessModelSuggestion
                {
                    ModelName = "Micro-SaaS (Software as a Service)",
                    Category = "Technology / Software",
                    Complexity = "High",
                    InitialInvestment = 100m, // Hosting, Dominio, Herramientas Dev
                    PotentialRoi = 1000m, // Potencial de retorno masivo
                    RiskLevel = "Medium",
                    EstimatedTimeCommitment = "20h+/week (Inicial)",
                    Scalability = "Exponential",
                    RequiredSkills = new List<string> { "Desarrollo de Software (.NET/JS)", "Gestión de Producto", "Ventas B2B", "Soporte Técnico" },
                    Description = "Desarrollo de soluciones de software de nicho con suscripción recurrente. Una vez construido, el costo marginal por nuevo usuario es cercano a cero."
                }
            };
        }

        /// <summary>
        /// Simula el análisis de un módulo específico del Wealth OS.
        /// </summary>
        public ModuleResult AnalyzeModule(int moduleNumber)
        {
            if (moduleNumber == 7)
            {
                var assets = _assetService.GetAssetsAsync().Result;
                var analysis = _assetService.AnalyzePortfolio(assets);
                return new ModuleResult
                {
                    ModuleNumber = 7,
                    ModuleName = "Asset Allocation",
                    Status = analysis.HealthScore > 80 ? "Healthy" : "Warning",
                    Score = analysis.HealthScore,
                    AnalyzedDate = DateTime.Now
                };
            }

            if (moduleNumber == 10)
            {
                var taxResult = _taxService.AnalyzeTaxSituationAsync().Result;
                return new ModuleResult
                {
                    ModuleNumber = 10,
                    ModuleName = "Tax Optimization",
                    Status = taxResult.OptimizationScore > 70 ? "Healthy" : "Warning",
                    Score = taxResult.OptimizationScore,
                    AnalyzedDate = DateTime.Now
                };
            }

            if (moduleNumber == 9)
            {
                var stressResult = _stressService.RunStressTestAsync().Result;
                return new ModuleResult
                {
                    ModuleNumber = 9,
                    ModuleName = "Resiliencia Financiera",
                    Status = stressResult.ResilienceScore > 80 ? "Healthy" : stressResult.ResilienceScore > 50 ? "Warning" : "Critical",
                    Score = stressResult.ResilienceScore,
                    AnalyzedDate = DateTime.Now
                };
            }

            if (moduleNumber == 3)
            {
                var profile = _riskService.GetLatestProfileAsync().Result;
                return new ModuleResult
                {
                    ModuleNumber = 3,
                    ModuleName = "Risk & Psychology",
                    Status = profile != null ? "Healthy" : "Pending",
                    Score = profile?.RiskToleranceScore ?? 0,
                    AnalyzedDate = profile?.AssessmentDate ?? DateTime.Now,
                    Recommendations = profile != null ? new List<string> { profile.Recommendations } : new List<string>()
                };
            }

            return new ModuleResult
            {
                ModuleNumber = moduleNumber,
                ModuleName = GetModuleName(moduleNumber),
                Status = "Pending",
                AnalyzedDate = DateTime.Now
            };
        }

        private string GetModuleName(int number) => number switch
        {
            1 => "Financial Safety",
            6 => "Income Vehicles",
            _ => $"Module {number}"
        };

        /// <summary>
        /// Construye el contexto financiero completo analizando transacciones y estado actual.
        /// </summary>
        public async Task<FinancialContext> BuildFinancialContextAsync()
        {
            var context = new FinancialContext();
            
            // 1. Resumen Actual
            context.CurrentSummary = await _dataService.GetFinancialSummaryAsync();

            // 2. Historial Mensual (Calculado desde transacciones)
            var transactions = await _dataService.GetAllTransactionsAsync();
            var history = transactions
                .GroupBy(t => t.Date.ToString("yyyy-MM"))
                .Select(g => {
                    var income = g.Where(t => t.IsIncome).Sum(t => t.Amount);
                    var expenses = g.Where(t => !t.IsIncome).Sum(t => t.Amount);
                    return new MonthlyMetric 
                    {
                        Month = g.Key,
                        Income = income,
                        Expenses = expenses,
                        Savings = income - expenses,
                        SavingsRate = income > 0 ? (double)((income - expenses) / income * 100) : 0
                    };
                })
                .OrderByDescending(m => m.Month)
                .ToList();

            context.MonthlyHistory = history.Select(m => new MonthlyRecord
            {
                Year = int.Parse(m.Month.Split('-')[0]),
                Month = int.Parse(m.Month.Split('-')[1]),
                Income = m.Income,
                Expenses = m.Expenses,
                Savings = m.Savings,
                SavingsRate = (decimal)m.SavingsRate
            }).ToList();

            // 3. Métricas Clave (Wealth OS KPIs)
            if (history.Count > 0)
            {
                var last3Months = history.Take(3).ToList();
                var avgExpenses = last3Months.Any() ? last3Months.Average(m => m.Expenses) : 0;
                
                // Runway (Meses de vida sin ingresos)
                context.KeyMetrics["RunwayMonths"] = avgExpenses > 0 ? context.CurrentSummary.TotalBalance / (double)avgExpenses : 0;
                
                // Tasa de Ahorro Promedio (L3M)
                context.KeyMetrics["SavingsRateL3M"] = last3Months.Average(m => m.SavingsRate);
            }

            // 4. Análisis de Negocios (Módulo 6) - Evaluado contra capital actual
            context.BusinessContext = AnalyzeBusinessPotential(context.CurrentSummary);

            return context;
        }

        /// <summary>
        /// Evalúa la viabilidad de los modelos de negocio basándose en el capital disponible y tendencias.
        /// </summary>
        public BusinessContext AnalyzeBusinessPotential(FinancialSummary summary)
        {
            var context = new BusinessContext();
            var templates = GetBusinessModelTemplates();
            
            // Simulación de tendencias de mercado (Wealth OS Knowledge Base)
            context.MarketTrends.Add("Digital / Publishing", 0.85); // Alta demanda, bajo riesgo
            context.MarketTrends.Add("Retail / Digital", 0.60); // Saturado pero viable
            context.MarketTrends.Add("Technology / Software", 0.95); // Crecimiento exponencial

            // Asumimos que el 30% del capital total es "Capital de Riesgo" disponible para invertir
            decimal investableCapital = (decimal)summary.TotalBalance * 0.3m;

            foreach (var template in templates)
            {
                var eval = new EvaluatedBusinessModel
                {
                    // Copiar propiedades base
                    ModelName = template.ModelName,
                    Category = template.Category,
                    Complexity = template.Complexity,
                    InitialInvestment = template.InitialInvestment,
                    PotentialRoi = template.PotentialRoi,
                    RiskLevel = template.RiskLevel,
                    RequiredSkills = new List<string>(template.RequiredSkills),
                    Description = template.Description,
                    EstimatedTimeCommitment = template.EstimatedTimeCommitment,
                    Scalability = template.Scalability,
                    
                    // Propiedades evaluadas
                    CapitalGap = Math.Max(0, template.InitialInvestment - investableCapital)
                };

                // Lógica de Puntuación (Heurística Wealth OS)
                double score = 100;

                // 1. Factor Capital
                if (eval.CapitalGap > 0) score -= 40; // Falta de capital penaliza fuerte
                else score += 10; // Capital suficiente bonifica

                // 2. Factor Complejidad vs ROI
                if (template.Complexity == "High" && template.PotentialRoi < 500) score -= 10;
                if (template.Complexity == "Low") score += 10;

                // 3. Factor Tendencia de Mercado
                if (context.MarketTrends.TryGetValue(template.Category, out double trend))
                {
                    score *= trend;
                }

                eval.SuitabilityScore = Math.Clamp(score, 0, 100);

                // Determinar Estado y Plan
                if (eval.SuitabilityScore >= 80)
                {
                    eval.Status = "Altamente Recomendado";
                    eval.ActionPlan = "Iniciar validación de mercado inmediata. Capital disponible.";
                }
                else if (eval.SuitabilityScore >= 50)
                {
                    eval.Status = "Viable con Reservas";
                    eval.ActionPlan = eval.CapitalGap > 0 
                        ? $"Ahorrar {eval.CapitalGap:C} adicionales antes de iniciar." 
                        : "Requiere capacitación en habilidades clave.";
                }
                else
                {
                    eval.Status = "No Recomendado";
                    eval.ActionPlan = "Riesgo demasiado alto para el perfil actual. Buscar alternativas de menor inversión.";
                }

                // Estimaciones financieras simples
                eval.EstimatedMonthlyNetProfit = template.PotentialRoi * 0.1m; // 10% del ROI potencial como mensualidad (simplificado)
                eval.TimeToBreakEvenMonths = eval.EstimatedMonthlyNetProfit > 0 
                    ? (int)(template.InitialInvestment / eval.EstimatedMonthlyNetProfit) 
                    : 0;

                // Proyecciones (Enriquecimiento)
                // Asumimos crecimiento lineal simple para MVP
                decimal annualProfit = eval.EstimatedMonthlyNetProfit * 12;
                eval.Projection = new BusinessModelProjection
                {
                    Year1Revenue = annualProfit * 1.5m, // Margen aprox
                    Year1Profit = annualProfit,
                    Year3Profit = annualProfit * (template.Scalability == "Exponential" ? 3.0m : 1.5m),
                    Year5Profit = annualProfit * (template.Scalability == "Exponential" ? 8.0m : 2.0m)
                };

                context.EvaluatedModels.Add(eval);
            }

            return context;
        }
    }
}