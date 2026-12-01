using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IWealthOSService
    {
        List<BusinessModelSuggestion> GetBusinessModelTemplates();
        ModuleResult AnalyzeModule(int moduleNumber);
        Task<FinancialContext> BuildFinancialContextAsync();
        BusinessContext AnalyzeBusinessPotential(FinancialSummary summary);
    }
}
