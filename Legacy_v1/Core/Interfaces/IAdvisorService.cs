using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IAdvisorService
    {
        Task<string> GetAdviceAsync(string userPrompt);
        Task<string> GetAutomaticFinancialAnalysisAsync();
        Task<bool> IsReadyAsync();
    }
}
