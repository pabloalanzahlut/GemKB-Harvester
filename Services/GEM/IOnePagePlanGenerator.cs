using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public interface IOnePagePlanGenerator
    {
        OnePagePlan GenerateOnePagePlan(UserFinancialData data, IPSDocument? ips = null);
        string GenerateOnePagePlanMarkdown(OnePagePlan plan);
        void SaveOnePagePlan(OnePagePlan plan, string filePath);
        OnePagePlan LoadOnePagePlan(string filePath);
    }
}
