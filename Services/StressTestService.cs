using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class StressTestService : IStressTestService
    {
        private readonly FinancialDataService _financialService;

        public StressTestService(FinancialDataService financialService)
        {
            _financialService = financialService;
        }

        public async Task<StressTestResult> RunStressTestAsync()
        {
            var health = await _financialService.GetFinancialHealthReportAsync();
            var result = new StressTestResult();

            // Escenario 1: Base (Situación Actual)
            result.Scenarios.Add(CalculateScenario(
                "Escenario Base",
                "Condiciones actuales de ingresos y gastos.",
                1.0m, 1.0m, 1.0m, health));

            // Escenario 2: Adverso (Recesión Moderada)
            // Ingresos -20%, Gastos +10% (Inflación), Portafolio -15%
            result.Scenarios.Add(CalculateScenario(
                "Escenario Adverso",
                "Recesión moderada: Ingresos -20%, Inflación +10%, Mercado -15%.",
                0.8m, 1.1m, 0.85m, health));

            // Escenario 3: Catastrófico (Cisne Negro)
            // Pérdida de empleo (Ingresos 0 o mínimos), Emergencia médica (+20% gastos), Crash mercado (-40%)
            result.Scenarios.Add(CalculateScenario(
                "Escenario Catastrófico",
                "Pérdida total de ingresos activos, emergencia médica y crash de mercado.",
                0.0m, 1.2m, 0.6m, health));

            // Calcular Score de Resiliencia
            result.ResilienceScore = CalculateResilienceScore(result.Scenarios);
            result.Recommendations = GenerateRecommendations(result.Scenarios);

            return result;
        }

        private StressTestScenario CalculateScenario(string name, string desc, decimal incFactor, decimal expFactor, decimal portFactor, FinancialHealthReport health)
        {
            var scenario = new StressTestScenario
            {
                Name = name,
                Description = desc,
                IncomeFactor = incFactor,
                ExpenseFactor = expFactor,
                PortfolioFactor = portFactor
            };

            scenario.ProjectedMonthlyIncome = (decimal)health.MonthlyIncome * incFactor;
            scenario.ProjectedMonthlyExpenses = (decimal)health.MonthlyExpenses * expFactor;
            scenario.ProjectedNetWorth = (decimal)health.NetWorth * portFactor;

            // Burn Rate: Cuánto dinero perdemos al mes
            var netFlow = scenario.ProjectedMonthlyIncome - scenario.ProjectedMonthlyExpenses;
            
            if (netFlow >= 0)
            {
                scenario.MonthlyBurnRate = 0;
                scenario.SurvivalMonths = 999; // Indefinido
                scenario.Status = "Secure";
            }
            else
            {
                scenario.MonthlyBurnRate = Math.Abs(netFlow);
                // Asumimos que el NetWorth es líquido para simplificar (en una versión avanzada separaríamos liquidez)
                scenario.SurvivalMonths = scenario.MonthlyBurnRate > 0 
                    ? scenario.ProjectedNetWorth / scenario.MonthlyBurnRate 
                    : 0;

                if (scenario.SurvivalMonths >= 12) scenario.Status = "Secure";
                else if (scenario.SurvivalMonths >= 6) scenario.Status = "Warning";
                else scenario.Status = "Critical";
            }

            return scenario;
        }

        private int CalculateResilienceScore(List<StressTestScenario> scenarios)
        {
            var catastrophic = scenarios.FirstOrDefault(s => s.Name == "Escenario Catastrófico");
            if (catastrophic == null) return 0;

            // 12 meses de supervivencia en escenario catastrófico = 100 puntos
            var score = (int)(catastrophic.SurvivalMonths / 12 * 100);
            return Math.Min(100, Math.Max(0, score));
        }

        private List<string> GenerateRecommendations(List<StressTestScenario> scenarios)
        {
            var recs = new List<string>();
            var catastrophic = scenarios.FirstOrDefault(s => s.Name == "Escenario Catastrófico");

            if (catastrophic != null)
            {
                if (catastrophic.SurvivalMonths < 3)
                    recs.Add("🔴 URGENTE: Aumentar fondo de emergencia. Supervivencia < 3 meses en crisis.");
                else if (catastrophic.SurvivalMonths < 6)
                    recs.Add("⚠️ Prioridad: Llevar fondo de emergencia a 6 meses de gastos.");
                else if (catastrophic.SurvivalMonths < 12)
                    recs.Add("✅ Buen camino. Objetivo ideal: 12 meses de antifragilidad.");
            }

            return recs;
        }
    }
}