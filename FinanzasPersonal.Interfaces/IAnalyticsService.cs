using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Interfaces
{
    public interface IAnalyticsService
    {
        Task<FinancialSummary> GetSummaryAsync();
    }
}
