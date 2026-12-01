using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM.Modules
{
    public class Module02CashFlow : IModuleExecutor
    {
        public WealthOSModule ModuleId => WealthOSModule.Module02_CashFlow;
        public string ModuleName => "Cash Flow y Automatización";

        public ModuleResult Execute(UserFinancialData data, Dictionary<string, object>? parameters = null)
        {
            var result = new ModuleResult { Success = true };

            var netCashFlow = data.MonthlyIncome - data.MonthlyExpenses;
            var savingsRate = data.MonthlyIncome > 0 ? netCashFlow / data.MonthlyIncome : 0;
            var fireNumber = netCashFlow > 0 ? (data.NetWorth > 0 ? data.NetWorth * 25 / netCashFlow : 0) : 0;
            var monthsToFIRE = netCashFlow > 0 ? (fireNumber - data.NetWorth) / netCashFlow : 0;

            result.Results["netCashFlow"] = netCashFlow;
            result.Results["savingsRate"] = savingsRate;
            result.Results["fireNumber"] = fireNumber;
            result.Results["monthsToFIRE"] = monthsToFIRE;
            result.Results["passiveIncomeRatio"] = data.MonthlyIncome > 0 
                ? data.PassiveIncomeMonthly / data.MonthlyIncome 
                : 0;

            result.Recommendations.Add($"Flujo de Caja Neto: {netCashFlow:C}/mes");
            result.Recommendations.Add($"Número FIRE: {fireNumber:C}");
            result.Recommendations.Add($"Meses para FIRE: {monthsToFIRE:0}");

            if (netCashFlow < 0)
                result.Recommendations.Add("⚠️ Flujo de caja negativo.'urgence Cut gastos.");

            if (savingsRate >= 0.5m)
                result.Recommendations.Add("✅ Tasa de ahorro excelente (>50%). Mr. Money Mustache estaría orgulloso.");

            if (savingsRate >= 0.2m && savingsRate < 0.5m)
                result.Recommendations.Add("✓ Buena tasa de ahorro. Considera reducir gastos no esenciales.");

            result.ActionItems.Add("Implementar presupuesto cero-based");
            result.ActionItems.Add("Automatizar transferencia de ahorro (día 1)");
            result.ActionItems.Add("Revisar suscripciones y cancelar duplicates");
            result.ActionItems.Add("Identificar gastos discrecionales");

            result.ExpertAnalysis = new ExpertMessage
            {
                ExpertRole = ExpertRole.PersonalFinanceExpert,
                ExpertName = "Experto en Finanzas Personales",
                Content = "Vicki Robin y Joe Dominguez ('Your Money or Your Life') enseñan: " +
                          "Tasa de ahorro >50% es la clave para libertad financiera. " +
                          "Buckminster Fuller añade: 'Haz más con menos'. Automatiza todo.",
                Type = MessageType.Analysis,
                SourceModule = ModuleId
            };

            return result;
        }

        public bool ValidateInput(UserFinancialData data)
        {
            return data.MonthlyIncome > 0 && data.MonthlyExpenses > 0;
        }

        public List<string> GetRequiredInputs()
        {
            return new List<string>
            {
                "Ingresos mensuales detallados",
                "Gastos fijos",
                "Gastos variables",
                "Suscripciones recurrentes",
                "Monto a automatizar"
            };
        }

        public ExpertMessage GetExpertGuidance(UserFinancialData data)
        {
            return new ExpertMessage
            {
                ExpertRole = ExpertRole.PersonalFinanceExpert,
                ExpertName = "Experto en Finanzas Personales",
                Content = "Chris Gardner dice: 'Disciplina diaria + propósito claro'. " +
                          "La automatización elimina la fricción y garantiza consistencia.",
                Type = MessageType.Recommendation,
                SourceModule = ModuleId
            };
        }

        public ModuleProgress GetProgressStatus(UserFinancialData data)
        {
            var progress = new ModuleProgress
            {
                Module = ModuleId,
                ProgressPercentage = ValidateInput(data) ? 100 : 0
            };

            if (ValidateInput(data))
            {
                progress.Status = CompletionStatus.Completed;
                progress.CompletedDate = DateTime.Now;
            }
            else
            {
                progress.Status = CompletionStatus.NotStarted;
            }

            return progress;
        }
    }
}
