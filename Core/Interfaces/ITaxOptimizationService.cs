using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ITaxOptimizationService
    {
        Task<TaxProfile> GetProfileAsync();
        Task SaveProfileAsync(TaxProfile profile);
        Task<TaxOptimizationResult> AnalyzeTaxSituationAsync();
    }
}
