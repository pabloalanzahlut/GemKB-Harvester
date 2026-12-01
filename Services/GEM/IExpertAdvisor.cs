using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public interface IExpertAdvisor
    {
        ExpertRole Role { get; }
        string ExpertName { get; }
        string Specialization { get; }
        string[] KeyPrinciples { get; }
        string[] GetApplicableModules();
        ExpertMessage Analyze(UserFinancialData data, WealthOSModule? currentModule = null);
        ExpertMessage Recommend(UserFinancialData data, string topic);
        ExpertMessage Validate(UserFinancialData data, List<string> proposedActions);
        ExpertMessage GetMultiExpertPerspective(UserFinancialData data, ExpertRole[] coExperts);
    }
}
