using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM.Modules
{
    public class Module03PerfilRiesgo : IModuleExecutor
    {
        public WealthOSModule ModuleId => WealthOSModule.Module03_PerfilRiesgo;
        public string ModuleName => "Perfil de Riesgo y Psicología";

        public ModuleResult Execute(UserFinancialData data, Dictionary<string, object>? parameters = null)
        {
            var result = new ModuleResult { Success = true };

            result.Results["riskTolerance"] = data.RiskTolerance;
            result.Results["riskCapacity"] = CalculateRiskCapacity(data);
            result.Results["riskRequired"] = CalculateRiskRequired(data);
            result.Results["appropriateRisk"] = Math.Min(data.RiskTolerance, (int)CalculateRiskCapacity(data));

            var behavioralScore = CalculateBehavioralScore(data);

            result.Results["behavioralScore"] = behavioralScore;
            result.Results["biases"] = data.BehavioralBiases;

            result.Recommendations.Add($"Tolerancia al Riesgo: {data.RiskTolerance}/10");
            result.Recommendations.Add($"Capacidad de Riesgo: {CalculateRiskCapacity(data):P0}");
            result.Recommendations.Add($"Puntuación Conductual: {behavioralScore}/100");

            if (behavioralScore < 60)
                result.Recommendations.Add("⚠️ Puntuación conductual baja. Revisar sesgos.");

            if (behavioralScore >= 80)
                result.Recommendations.Add("✅ Excelente control emocional ante volatilidad.");

            result.ActionItems.Add("Completar cuestionario de tolerancia al riesgo");
            result.ActionItems.Add("Identificar sesgos conductuales personales");
            result.ActionItems.Add("Practicar gratificación retardada");
            result.ActionItems.Add("Establecer reglas de inversión predefinidas");

            result.ExpertAnalysis = new ExpertMessage
            {
                ExpertRole = ExpertRole.FinancialExpert,
                ExpertName = "Financista Experto",
                Content = "Nassim Taleb advierte: 'Protege contra cisnes negros'. " +
                          "Charlie Munger enfatiza: 'Latticework of mental models'. " +
                          "Howard Marks añade: 'Second-level thinking'. " +
                          "La psicología es tan importante como los números.",
                Type = MessageType.Analysis,
                SourceModule = ModuleId
            };

            return result;
        }

        private decimal CalculateRiskCapacity(UserFinancialData data)
        {
            var emergencyFundRatio = data.EmergencyFund / (data.MonthlyExpenses * 12);
            var savingsRate = data.MonthlyIncome > 0 
                ? (data.MonthlyIncome - data.MonthlyExpenses) / data.MonthlyIncome 
                : 0;
            var incomeStability = 1.0m;

            return (emergencyFundRatio * 0.4m + savingsRate * 0.3m + incomeStability * 0.3m);
        }

        private decimal CalculateRiskRequired(decimal targetReturn, decimal riskFreeRate = 0.03m)
        {
            return targetReturn - riskFreeRate;
        }

        private int CalculateBehavioralScore(UserFinancialData data)
        {
            var score = 70;

            if (data.BehavioralBiases.Contains("FOMO"))
                score -= 10;
            if (data.BehavioralBiases.Contains("AversionPerdida"))
                score -= 5;
            if (data.BehavioralBiases.Contains("ExcesoConfianza"))
                score -= 10;
            if (data.BehavioralBiases.Contains("Recencia"))
                score -= 5;

            if (data.RiskTolerance >= 7)
                score += 5;
            if (data.InvestmentHorizonYears >= 20)
                score += 10;
            if (data.EmergencyFundMonths >= 12)
                score += 10;

            return Math.Max(0, Math.Min(100, score));
        }

        public bool ValidateInput(UserFinancialData data)
        {
            return data.RiskTolerance > 0 && data.RiskTolerance <= 10;
        }

        public List<string> GetRequiredInputs()
        {
            return new List<string>
            {
                "Cuestionario de tolerancia al riesgo",
                "Historial de reacciones a pérdidas",
                "Sesgos conductuales identificados",
                "Horizonte de inversión"
            };
        }

        public ExpertMessage GetExpertGuidance(UserFinancialData data)
        {
            return new ExpertMessage
            {
                ExpertRole = ExpertRole.FinancialExpert,
                ExpertName = "Financista Experto",
                Content = "Warren Buffett enseña: 'Invierte en lo que entiendes'. " +
                          "No dejes que el miedo o la euforia te alejen de tu estrategia.",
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
