using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public interface IModuleExecutor
    {
        WealthOSModule ModuleId { get; }
        string ModuleName { get; }
        ModuleResult Execute(UserFinancialData data, Dictionary<string, object>? parameters = null);
        bool ValidateInput(UserFinancialData data);
        List<string> GetRequiredInputs();
        ExpertMessage GetExpertGuidance(UserFinancialData data);
        ModuleProgress GetProgressStatus(UserFinancialData data);
    }

    public class ModuleResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, object> Results { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
        public List<string> ActionItems { get; set; } = new();
        public ExpertMessage? ExpertAnalysis { get; set; }
    }
}
