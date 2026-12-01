using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public interface IGEMSessionManager
    {
        GEMSession CurrentSession { get; }
        void StartNewSession();
        void SetActiveModule(WealthOSModule module);
        void SetActiveExpert(ExpertRole expert);
        void AddMessage(ExpertMessage message);
        void UpdateUserData(UserFinancialData data);
        void GenerateIPS();
        void GenerateOnePagePlan();
        List<ExpertMessage> GetConversationHistory();
        ModuleProgress GetModuleProgress(WealthOSModule module);
        void CompleteModule(WealthOSModule module);
    }
}
