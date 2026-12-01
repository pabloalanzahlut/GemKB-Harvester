using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IAnalyticsService
    {
        Task<FinancialSummary> GetSummaryAsync();
    }
}