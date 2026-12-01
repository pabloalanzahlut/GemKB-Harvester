using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM.Modules
{
    public class Module01Diagnostico : IModuleExecutor
    {
        public WealthOSModule ModuleId => WealthOSModule.Module01_Diagnostico;
        public string ModuleName => "Diagnóstico Inicial";

        public ModuleResult Execute(UserFinancialData data, Dictionary<string, object>? parameters = null)
        {
            var result = new ModuleResult { Success = true };

            var netWorth = data.TotalAssets - data.TotalLiabilities;
            var debtToEquity = data.TotalLiabilities / (netWorth > 0 ? netWorth : 1);
            var monthlySavings = data.MonthlyIncome - data.MonthlyExpenses;
            var savingsRate = data.MonthlyIncome > 0 ? monthlySavings / data.MonthlyIncome : 0;

            result.Results["netWorth"] = netWorth;
            result.Results["debtToEquityRatio"] = debtToEquity;
            result.Results["monthlySavings"] = monthlySavings;
            result.Results["savingsRate"] = savingsRate;
            result.Results["liquidityRatio"] = data.EmergencyFund / (data.MonthlyExpenses > 0 ? data.MonthlyExpenses : 1);

            result.Recommendations.Add($"Patrimonio Neto: {netWorth:C}");
            result.Recommendations.Add($"Ratio Deuda/Patrimonio: {debtToEquity:P1}");
            result.Recommendations.Add($"Tasa de Ahorro: {savingsRate:P1}");

            if (savingsRate < 0.1m)
                result.Recommendations.Add("⚠️ Tu tasa de ahorro está por debajo del 10%. Revisar gastos.");

            if (savingsRate >= 0.5m)
                result.Recommendations.Add("✅ Excelente tasa de ahorro (>50%). En camino a FIRE.");

            if (debtToEquity > 0.5m)
                result.Recommendations.Add("⚠️ Ratio de deuda elevado. Priorizar pago de deuda.");

            result.ActionItems.Add("Calcular patrimonio neto actual");
            result.ActionItems.Add("Revisar todos los activos y pasivos");
            result.ActionItems.Add("Establecer baseline de gastos");

            result.ExpertAnalysis = new ExpertMessage
            {
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = "El diagnóstico inicial es el foundation de tu plan. " +
                          "Según John Boke, 'Costos bajos + tiempo = riqueza'. " +
                          "Primero conoce tus números antes de actuar.",
                Type = MessageType.Analysis,
                SourceModule = ModuleId
            };

            return result;
        }

        public bool ValidateInput(UserFinancialData data)
        {
            return data.MonthlyIncome > 0 || data.TotalAssets > 0;
        }

        public List<string> GetRequiredInputs()
        {
            return new List<string>
            {
                "Ingresos mensuales",
                "Gastos mensuales",
                "Total activos",
                "Total pasivos",
                "Fondo de emergencia"
            };
        }

        public ExpertMessage GetExpertGuidance(UserFinancialData data)
        {
            return new ExpertMessage
            {
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = "Benjamin Graham enseña: 'Invierte con margen de seguridad'. " +
                          "El diagnóstico debe ser conservador y realista.",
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
