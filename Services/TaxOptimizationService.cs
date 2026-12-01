using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class TaxOptimizationService : ITaxOptimizationService
    {
        private readonly SqliteDataService _dataService;
        private readonly FinancialDataService _financialService;

        public TaxOptimizationService(SqliteDataService dataService, FinancialDataService financialService)
        {
            _dataService = dataService;
            _financialService = financialService;
        }

        public async Task<TaxProfile> GetProfileAsync()
        {
            return await _dataService.GetTaxProfileAsync();
        }

        public async Task SaveProfileAsync(TaxProfile profile)
        {
            await _dataService.SaveTaxProfileAsync(profile);
        }

        public async Task<TaxOptimizationResult> AnalyzeTaxSituationAsync()
        {
            var profile = await _dataService.GetTaxProfileAsync();
            var transactions = await _financialService.GetAllTransactionsAsync();
            
            // Filtrar transacciones del año actual
            var currentYearTxs = transactions.Where(t => t.Date.Year == DateTime.Now.Year).ToList();

            // Si el ingreso anual en perfil es 0, intentar estimarlo de transacciones
            if (profile.AnnualGrossIncome == 0)
            {
                profile.AnnualGrossIncome = currentYearTxs.Where(t => t.IsIncome).Sum(t => t.Amount);
            }

            var result = new TaxOptimizationResult
            {
                GrossIncome = profile.AnnualGrossIncome,
                AnalysisDate = DateTime.Now
            };

            // 1. Identificar Oportunidades de Deducción
            result.Opportunities = IdentifyDeductions(currentYearTxs);

            // 2. Calcular Base Imponible
            var totalDeductions = result.Opportunities.Sum(o => o.CurrentSpending);
            result.TaxableIncome = Math.Max(0, result.GrossIncome - totalDeductions);

            // 3. Estimar Impuestos (Modelo Simplificado Progresivo)
            result.EstimatedTax = CalculateEstimatedTax(result.TaxableIncome);
            result.EffectiveTaxRate = result.GrossIncome > 0 ? (result.EstimatedTax / result.GrossIncome) * 100 : 0;

            // 4. Calcular Ahorro Potencial (Si se maximizaran deducciones)
            var maxDeductions = result.Opportunities.Sum(o => o.MaxDeductionAmount);
            var taxWithMaxDeductions = CalculateEstimatedTax(Math.Max(0, result.GrossIncome - maxDeductions));
            result.PotentialSavings = result.EstimatedTax - taxWithMaxDeductions;

            // 5. Generar Estrategias
            result.Strategies = GenerateStrategies(result);
            result.OptimizationScore = CalculateScore(result);

            return result;
        }

        private List<DeductionOpportunity> IdentifyDeductions(List<Transaction> transactions)
        {
            var opportunities = new List<DeductionOpportunity>();

            // Salud
            var healthSpending = transactions.Where(t => !t.IsIncome && (t.Category.Contains("Salud") || t.Category.Contains("Médico"))).Sum(t => t.Amount);
            opportunities.Add(new DeductionOpportunity { Category = "Salud", Description = "Gastos médicos y seguros", MaxDeductionAmount = 5000, CurrentSpending = healthSpending });

            // Educación
            var eduSpending = transactions.Where(t => !t.IsIncome && (t.Category.Contains("Educación") || t.Category.Contains("Cursos"))).Sum(t => t.Amount);
            opportunities.Add(new DeductionOpportunity { Category = "Educación", Description = "Matrículas y materiales", MaxDeductionAmount = 3000, CurrentSpending = eduSpending });

            // Donaciones
            var donationSpending = transactions.Where(t => !t.IsIncome && (t.Category.Contains("Donación") || t.Category.Contains("Caridad"))).Sum(t => t.Amount);
            opportunities.Add(new DeductionOpportunity { Category = "Donaciones", Description = "Entidades benéficas", MaxDeductionAmount = 2000, CurrentSpending = donationSpending });

            // Retiro (Inversiones categorizadas como Retiro)
            var retirementSpending = transactions.Where(t => !t.IsIncome && (t.Category.Contains("Retiro") || t.Category.Contains("Pensión"))).Sum(t => t.Amount);
            opportunities.Add(new DeductionOpportunity { Category = "Plan de Retiro", Description = "Aportes a planes de pensiones", MaxDeductionAmount = 8000, CurrentSpending = retirementSpending });

            return opportunities;
        }

        private decimal CalculateEstimatedTax(decimal taxableIncome)
        {
            // Brackets simplificados (Ejemplo genérico)
            if (taxableIncome <= 10000) return 0;
            if (taxableIncome <= 30000) return (taxableIncome - 10000) * 0.15m;
            if (taxableIncome <= 60000) return 3000 + (taxableIncome - 30000) * 0.25m;
            return 10500 + (taxableIncome - 60000) * 0.35m;
        }

        private List<string> GenerateStrategies(TaxOptimizationResult result)
        {
            var strategies = new List<string>();
            
            var retirementOpp = result.Opportunities.FirstOrDefault(o => o.Category == "Plan de Retiro");
            if (retirementOpp != null && retirementOpp.UtilizationPercentage < 100)
            {
                strategies.Add($"Aumentar aportes a retiro. Espacio disponible: {(retirementOpp.MaxDeductionAmount - retirementOpp.CurrentSpending):C0}");
            }

            if (result.EffectiveTaxRate > 20)
            {
                strategies.Add("Considerar diferimiento de ingresos o adelanto de gastos deducibles antes de fin de año.");
            }

            strategies.Add("Revisar retenciones en nómina para evitar pagos excesivos.");
            return strategies;
        }

        private int CalculateScore(TaxOptimizationResult result)
        {
            var utilization = result.Opportunities.Sum(o => o.CurrentSpending) / Math.Max(1, result.Opportunities.Sum(o => o.MaxDeductionAmount));
            return Math.Min(100, (int)(utilization * 100));
        }
    }
}